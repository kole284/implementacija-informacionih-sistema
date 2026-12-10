using KlinikaA1.DataAccess;
using KlinikaA1.Domain;
using KlinikaA1.Domain.Sifarnici;
using KlinikaA1.Domain.Zakazivanja;
using KlinikaA1.Services.Interfaces.Kes;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KlinikaA1.Services.Zakazivanja;

/// <summary>
/// Worker logika (varijanta C): uzima zahtev sa queue-a, proverava pravila i upisuje zakazivanje
/// kao Aktivno ili Odbijeno – u jednoj transakciji zajedno sa promo-kodom i outbox događajem.
/// </summary>
public class ObradaZahtevaServis(
    Context db,
    ProveraTermina provera,
    IKursServis kurs,
    ICacheService kes,
    TimeProvider sat,
    ILogger<ObradaZahtevaServis> log) : IObradaZahtevaServis
{
    public async Task Obradi(ZahtevZaZakazivanjePoruka poruka, CancellationToken ct)
    {
        // Idempotentnost: ista poruka može stići dvaput (pad worker-a pre XACK) – drugi put ne radimo ništa
        if (await db.Zakazivanja.AnyAsync(z => z.KodRezervacije == poruka.KodRezervacije, ct))
        {
            log.LogInformation("Zahtev {Kod} je već obrađen – preskačem.", poruka.KodRezervacije);
            return;
        }

        var sada = sat.GetUtcNow().UtcDateTime;
        var z = poruka.Zahtev;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await ZakljucavanjeTermina.Zakljucaj(db, ct);

        var zakazivanje = new Zakazivanje
        {
            KodRezervacije = poruka.KodRezervacije,
            KreiranoU = poruka.PrimljenoU,
            Pacijent = new PodaciPacijenta
            {
                Ime = z.Pacijent.Ime.Trim(), Prezime = z.Pacijent.Prezime.Trim(), Jmbg = z.Pacijent.Jmbg,
                DatumRodjenja = z.Pacijent.DatumRodjenja, Email = z.Pacijent.Email.Trim().ToLowerInvariant(),
                Telefon = z.Pacijent.Telefon.Trim(), Adresa = z.Pacijent.Adresa?.Trim()
            },
            BrojPolise = z.BrojPolise?.Trim()
        };

        try
        {
            await ProveriIAktiviraj(zakazivanje, z, sada, ct);
            log.LogInformation("Zakazivanje {Kod} AKTIVNO ({Broj} usluga, {Iznos} RSD).",
                zakazivanje.KodRezervacije, zakazivanje.Stavke.Count, zakazivanje.Obracun.UkupnoRsd);
        }
        catch (DomainException ex)
        {
            // Poslovno pravilo prekršeno → upisujemo kao Odbijeno (bez stavki i obračuna), korisnik vidi razlog kroz Read
            db.ChangeTracker.Clear();
            await PripremiOdbijeno(zakazivanje, z);
            zakazivanje.Odbij(ex.Message);
            db.Zakazivanja.Add(zakazivanje);
            log.LogInformation("Zakazivanje {Kod} ODBIJENO: {Razlog}", zakazivanje.KodRezervacije, ex.Message);
        }

        await db.SaveChangesAsync(ct);

        // ID zakazivanja postoji tek posle prvog upisa – zato se događaj dodaje u drugom koraku iste transakcije
        if (zakazivanje.Status == StatusZakazivanja.Aktivno)
        {
            db.Outbox.Add(OutboxFabrika.Napravi(TipDogadjaja.ZakazivanjeKreirano, zakazivanje, sada));
            await db.SaveChangesAsync(ct);
        }

        await tx.CommitAsync(ct);

        // Tek posle commit-a: oznaka „u obradi“ više ne treba, a slobodni termini su se promenili
        await kes.Obrisi(RedisTokovi.UObradi(zakazivanje.KodRezervacije));
        if (zakazivanje.Status == StatusZakazivanja.Aktivno)
            await kes.ObrisiPoPrefiksu(ZakazivanjeServis.PrefiksTermina);
    }

    private async Task ProveriIAktiviraj(Zakazivanje zakazivanje, ZakazivanjeZahtev z, DateTime sada, CancellationToken ct)
    {
        var valuta = await db.Valute.FirstOrDefaultAsync(v => v.ID == z.ValutaId, ct);
        if (valuta is not { JeAktivan: true })
            throw new DomainException("Izabrana valuta nije dostupna.");
        zakazivanje.Valuta = valuta;

        decimal procenatOsiguranja = 0;
        if (z.OsiguravajucaKucaId is { } osigId)
        {
            var kuca = await db.OsiguravajuceKuce.FirstOrDefaultAsync(o => o.ID == osigId, ct);
            if (kuca is not { JeAktivan: true })
                throw new DomainException("Izabrana osiguravajuća kuća nije dostupna.");
            if (string.IsNullOrWhiteSpace(z.BrojPolise))
                throw new DomainException("Uz osiguravajuću kuću je obavezan broj polise.");
            zakazivanje.OsiguravajucaKuca = kuca;
            procenatOsiguranja = kuca.ProcenatPokrica;
        }

        var stavke = await provera.ProveriStavke(z.Stavke, z.Pacijent.Jmbg, sada);

        PromoKod? promo = null;
        if (!string.IsNullOrWhiteSpace(z.PromoKod))
        {
            var kod = z.PromoKod.Trim().ToUpperInvariant();
            promo = await db.PromoKodovi.Include(p => p.GenerisanZaZakazivanje)
                        .FirstOrDefaultAsync(p => p.Kod == kod, ct)
                    ?? throw new DomainException($"Promo-kod {kod} ne postoji.");
            if (!promo.MozeSeIskoristiti(sada))
                throw new DomainException($"Promo-kod {kod} nije važeći ({promo.Status}).");
            if (promo.GenerisanZaZakazivanje.Pacijent.Email == zakazivanje.Pacijent.Email)
                throw new DomainException("Promo-kod ne može iskoristiti isti pacijent kome je dodeljen.");
        }

        // Spoljni servis – ako nije dostupan, izuzetak NIJE DomainException: poruka ostaje na queue-u i ponavlja se
        var srednjiKurs = await kurs.SrednjiKurs(valuta.Kod, ct);

        zakazivanje.Stavke = stavke;
        zakazivanje.Obracun = KalkulatorCene.Izracunaj(stavke, procenatOsiguranja, promo?.ProcenatPopusta ?? 0, srednjiKurs);

        if (promo is not null)
        {
            promo.Iskoristi(sada); // Vazeci → Iskoriscen, beleži se trenutak
            zakazivanje.IskorisceniPromoKod = promo;
        }

        zakazivanje.Aktiviraj(new PromoKod
        {
            Kod = GeneratorKoda.PromoKod(),
            ProcenatPopusta = PoslovnaPravila.PromoKodProcenatPopusta,
            VaziDo = sada.AddDays(PoslovnaPravila.PromoKodVaziDana)
        });

        db.Zakazivanja.Add(zakazivanje);
    }

    /// <summary>Odbijeno zakazivanje se čuva radi istorije; reference moraju biti validne (FK).</summary>
    private async Task PripremiOdbijeno(Zakazivanje zakazivanje, ZakazivanjeZahtev z)
    {
        zakazivanje.Stavke = [];
        zakazivanje.Obracun = new Obracun();
        zakazivanje.IskorisceniPromoKod = null;
        zakazivanje.Valuta = null!;
        zakazivanje.OsiguravajucaKuca = null;
        zakazivanje.OsiguravajucaKucaID = await db.OsiguravajuceKuce.AnyAsync(o => o.ID == z.OsiguravajucaKucaId)
            ? z.OsiguravajucaKucaId : null;
        zakazivanje.ValutaID = await db.Valute.AnyAsync(v => v.ID == z.ValutaId)
            ? z.ValutaId
            : await db.Valute.Where(v => v.Kod == Valuta.BaznaValuta).Select(v => v.ID).FirstAsync();
    }
}

/// <summary>
/// Sva „zauzimanja“ termina (worker Create i sinhroni Update) se serijalizuju jednom Postgres advisory bravom.
/// Bez nje bi Update u API-ju i worker mogli istovremeno da zauzmu isti termin (provera pa upis nije atomično).
/// Brava se automatski oslobađa na kraju transakcije.
/// </summary>
public static class ZakljucavanjeTermina
{
    private const long KljucBrave = 4_242_001;

    public static Task Zakljucaj(Context db, CancellationToken ct = default) =>
        db.Database.ExecuteSqlRawAsync($"SELECT pg_advisory_xact_lock({KljucBrave})", ct);
}
