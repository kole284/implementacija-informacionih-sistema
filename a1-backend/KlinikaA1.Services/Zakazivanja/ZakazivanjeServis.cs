using System.Text.Json;
using KlinikaA1.DataAccess;
using KlinikaA1.Domain;
using KlinikaA1.Domain.Zakazivanja;
using KlinikaA1.Services.Interfaces;
using KlinikaA1.Services.Interfaces.Kes;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace KlinikaA1.Services.Zakazivanja;

public class ZakazivanjeServis(
    Context db,
    ProveraTermina provera,
    IKursServis kurs,
    ICacheService kes,
    IConnectionMultiplexer redis,
    TimeProvider sat) : IZakazivanjeServis
{
    public const string PrefiksTermina = KljuceviKesa.Termini;
    private const string KljucPonude = "sifarnik:ponuda:usluge";

    private DateTime Sada => sat.GetUtcNow().UtcDateTime;

    // ================================================================== Search

    public Task<List<PonudaUslugeDto>> PonudaUsluga() =>
        kes.ProcitajIliUcitaj(KljucPonude, async () =>
        {
            var cenovnik = await provera.VazeciCenovnik(DateOnly.FromDateTime(Vreme.ULokalno(Sada)));
            if (cenovnik is null) return [];
            var usluge = await db.Usluge.AsNoTracking()
                .Where(u => u.Status == StatusSifarnika.Aktivan
                            && u.LekarUsluge.Any(lu => lu.Lekar.Status == StatusSifarnika.Aktivan))
                .OrderBy(u => u.Naziv)
                .ToListAsync();
            return usluge
                .Where(u => cenovnik.CenaZa(u.ID) is not null)
                .Select(u => new PonudaUslugeDto(u.ID, u.Naziv, u.Opis, u.TrajanjeMin, cenovnik.CenaZa(u.ID)!.Value))
                .ToList();
        });

    public Task<List<SlobodniTerminiLekaraDto>> SlobodniTermini(long uslugaId, DateOnly datum) =>
        // Kratak TTL: termini se menjaju sa svakim zakazivanjem (a i keš se tada briše)
        kes.ProcitajIliUcitaj($"{PrefiksTermina}{uslugaId}:{datum:yyyy-MM-dd}",
            () => provera.SlobodniTermini(uslugaId, datum, Sada), TimeSpan.FromMinutes(1));

    // ================================================================== Create (→ queue)

    public async Task<ZahtevPrihvacenDto> Prihvati(ZakazivanjeZahtev zahtev)
    {
        var kod = GeneratorKoda.KodRezervacije();
        var email = zahtev.Pacijent.Email.Trim().ToLowerInvariant();
        var poruka = new ZahtevZaZakazivanjePoruka(kod, Sada, zahtev);

        // Oznaka „u obradi“ – da Read može da odgovori i pre nego što worker upiše zakazivanje
        await kes.Upisi(RedisTokovi.UObradi(kod), email, TimeSpan.FromDays(1));

        // XADD na Redis Stream: poruka ostaje sačuvana dok je worker ne potvrdi (XACK),
        // za razliku od Pub/Sub-a gde se gubi ako trenutno niko ne sluša
        await redis.GetDatabase().StreamAddAsync(RedisTokovi.ZahteviZaZakazivanje,
            [new NameValueEntry("kod", kod), new NameValueEntry("poruka", JsonSerializer.Serialize(poruka, RedisTokovi.Json))]);

        return new ZahtevPrihvacenDto(kod, email, StatusZakazivanja.UObradi);
    }

    // ================================================================== Read

    public async Task<ZakazivanjeDto> Procitaj(string kod, string email)
    {
        var (kodN, emailN) = Normalizuj(kod, email);
        var z = await Ucitaj(kodN, emailN, pracenje: false);
        if (z is not null) return Mapiraj(z);

        // Nije još u bazi – da li je na queue-u?
        var naCekanju = await kes.Procitaj<string>(RedisTokovi.UObradi(kodN));
        if (naCekanju == emailN)
            return new ZakazivanjeDto(kodN, StatusZakazivanja.UObradi, null, null, null, null, null, null, null,
                [], null, null, null, false, null);

        throw new ZakazivanjeNijePronadjenoException();
    }

    // ================================================================== Update (sinhrono)

    public async Task<ZakazivanjeDto> Izmeni(string kod, IzmenaZahtev zahtev)
    {
        var (kodN, emailN) = Normalizuj(kod, zahtev.Email);

        await using var tx = await db.Database.BeginTransactionAsync();
        await ZakljucavanjeTermina.Zakljucaj(db);

        var z = await Ucitaj(kodN, emailN, pracenje: true) ?? throw new ZakazivanjeNijePronadjenoException();
        if (!z.MozeSeMenjati(Sada))
            throw new DomainException(z.Status == StatusZakazivanja.Aktivno
                ? $"Izmena je moguća najkasnije {PoslovnaPravila.RokIzmeneSati}h pre prvog termina."
                : $"Zakazivanje u statusu {z.Status} se ne može menjati.");

        var noveStavke = await provera.ProveriStavke(zahtev.Stavke, z.Pacijent.Jmbg, Sada, izuzmiZakazivanjeId: z.ID);

        // Ponovni obračun: važeći cenovnik (u stavkama), današnji kurs, isti procenti popusta
        var noviObracun = KalkulatorCene.Izracunaj(noveStavke,
            z.OsiguravajucaKuca?.ProcenatPokrica ?? 0,
            z.IskorisceniPromoKod?.ProcenatPopusta ?? 0,
            await kurs.SrednjiKurs(z.Valuta.Kod));

        z.Izmeni(noveStavke, noviObracun, Sada);
        db.Outbox.Add(OutboxFabrika.Napravi(TipDogadjaja.ZakazivanjeIzmenjeno, z, Sada));
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        await kes.ObrisiPoPrefiksu(PrefiksTermina);
        return Mapiraj(z);
    }

    // ================================================================== Cancel

    public async Task<ZakazivanjeDto> Otkazi(string kod, OtkazivanjeZahtev zahtev)
    {
        var (kodN, emailN) = Normalizuj(kod, zahtev.Email);
        var z = await Ucitaj(kodN, emailN, pracenje: true) ?? throw new ZakazivanjeNijePronadjenoException();

        z.Otkazi(Sada); // proverava status i rok; promo-kod → Nevazeci
        db.Outbox.Add(OutboxFabrika.Napravi(TipDogadjaja.ZakazivanjeOtkazano, z, Sada));
        await db.SaveChangesAsync(); // jedna SaveChanges = jedna transakcija (zakazivanje + promo + outbox)

        await kes.ObrisiPoPrefiksu(PrefiksTermina);
        return Mapiraj(z);
    }

    // ================================================================== pomoćne

    private Task<Zakazivanje?> Ucitaj(string kod, string email, bool pracenje)
    {
        IQueryable<Zakazivanje> upit = db.Zakazivanja
            .Include(x => x.Stavke).ThenInclude(s => s.Usluga)
            .Include(x => x.Stavke).ThenInclude(s => s.Lekar)
            .Include(x => x.Valuta)
            .Include(x => x.OsiguravajucaKuca)
            .Include(x => x.GenerisaniPromoKod)
            .Include(x => x.IskorisceniPromoKod)
            .AsSplitQuery();
        if (!pracenje) upit = upit.AsNoTracking();
        // Kod I email moraju da se poklope – inače 404 (ne otkrivamo da li kod postoji)
        return upit.FirstOrDefaultAsync(x => x.KodRezervacije == kod && x.Pacijent.Email == email);
    }

    private static (string Kod, string Email) Normalizuj(string kod, string email) =>
        (kod.Trim().ToUpperInvariant(), email.Trim().ToLowerInvariant());

    private ZakazivanjeDto Mapiraj(Zakazivanje z)
    {
        var p = z.Pacijent;
        var imaStavke = z.Stavke.Count > 0;
        return new ZakazivanjeDto(
            z.KodRezervacije, z.Status, z.RazlogOdbijanja,
            new PacijentZahtev(p.Ime, p.Prezime, p.Jmbg, p.DatumRodjenja, p.Email, p.Telefon, p.Adresa),
            z.OsiguravajucaKuca?.Naziv, z.BrojPolise,
            z.Status == StatusZakazivanja.Odbijeno ? null : new ObracunDto(
                z.Obracun.OsnovicaRsd, z.Obracun.PopustOsiguranjeRsd, z.Obracun.PopustPromoRsd,
                z.Obracun.UkupnoRsd, z.Valuta.Kod, z.Obracun.Kurs, z.Obracun.UkupnoValuta),
            z.GenerisaniPromoKod is { } g ? new PromoKodDto(g.Kod, g.ProcenatPopusta, g.Status, g.VaziDo) : null,
            z.IskorisceniPromoKod?.Kod,
            z.Stavke.OrderBy(s => s.Rb).Select(s => new StavkaDto(s.Rb, s.UslugaID, s.Usluga.Naziv, s.LekarID,
                $"{s.Lekar.Ime} {s.Lekar.Prezime}", s.Pocetak, s.Kraj, s.CenaRsd)).ToList(),
            z.KreiranoU, z.IzmenjenoU, z.OtkazanoU,
            imaStavke && z.MozeSeMenjati(Sada),
            imaStavke ? z.PocetakPrveStavke.AddHours(-PoslovnaPravila.RokIzmeneSati) : null);
    }
}

public class ZakazivanjeNijePronadjenoException()
    : NijePronadjenoException("zakazivanja", 0)
{
    public override string Message => "Zakazivanje sa tim kodom i email adresom ne postoji.";
}
