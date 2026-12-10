using KlinikaA1.DataAccess;
using KlinikaA1.Domain;
using KlinikaA1.Domain.Sifarnici;
using KlinikaA1.Domain.Zakazivanja;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA1.Services.Zakazivanja;

/// <summary>
/// Poslovna pravila za stavke custom paketa (sekcija 3 u docs/model-a1.md).
/// Koristi je worker (Create) i servis (Update). Ako je bilo koje pravilo prekršeno – DomainException
/// sa porukom koja se čuva kao razlog odbijanja.
/// </summary>
public class ProveraTermina(Context db)
{
    /// <summary>Korak u kom se nude termini u pretrazi (09:00, 09:15, 09:30…).</summary>
    public static readonly TimeSpan KorakTermina = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Proverava stavke i vraća ih kao domenske objekte sa snapshot cenom, krajem i smenom.
    /// </summary>
    /// <param name="izuzmiZakazivanjeId">Kod izmene: stavke samog zakazivanja ne „zauzimaju“ termin.</param>
    public async Task<List<StavkaZakazivanja>> ProveriStavke(
        IReadOnlyList<StavkaZahtev> zahtevi, string jmbgPacijenta, DateTime sadaUtc, long? izuzmiZakazivanjeId = null)
    {
        // 1. Broj stavki
        if (zahtevi.Count is < PoslovnaPravila.MinStavkiUPaketu or > PoslovnaPravila.MaxStavkiUPaketu)
            throw new DomainException(
                $"Custom paket mora imati od {PoslovnaPravila.MinStavkiUPaketu} do {PoslovnaPravila.MaxStavkiUPaketu} usluga.");

        var sortirani = zahtevi.Select(z => z with { Pocetak = UUtc(z.Pocetak) }).OrderBy(z => z.Pocetak).ToList();

        // 2. Rokovi
        var prvi = sortirani[0].Pocetak;
        if (prvi < sadaUtc.AddHours(PoslovnaPravila.MinSatiUnapred))
            throw new DomainException($"Prvi termin mora biti najranije {PoslovnaPravila.MinSatiUnapred}h od zakazivanja.");
        if (sortirani[^1].Pocetak > sadaUtc.AddDays(PoslovnaPravila.MaxDanaUnapred))
            throw new DomainException($"Termini mogu biti najkasnije {PoslovnaPravila.MaxDanaUnapred} dana unapred.");
        if (sortirani.Any(z => Vreme.ULokalno(z.Pocetak).Minute % 5 != 0 || z.Pocetak.Second != 0))
            throw new DomainException("Početak termina mora biti na pun petominutni interval.");

        // 3. Šifarnici – učitaj sve odjednom
        var uslugeIds = sortirani.Select(z => z.UslugaId).Distinct().ToList();
        var lekariIds = sortirani.Select(z => z.LekarId).Distinct().ToList();
        var usluge = await db.Usluge.AsNoTracking().Where(u => uslugeIds.Contains(u.ID)).ToDictionaryAsync(u => u.ID);
        var lekari = await db.Lekari.AsNoTracking().Include(l => l.LekarUsluge)
            .Where(l => lekariIds.Contains(l.ID)).ToDictionaryAsync(l => l.ID);
        var cenovnik = await VazeciCenovnik(DateOnly.FromDateTime(Vreme.ULokalno(sadaUtc)))
                       ?? throw new DomainException("Trenutno ne postoji važeći cenovnik usluga.");

        var datumi = sortirani.Select(z => DateOnly.FromDateTime(Vreme.ULokalno(z.Pocetak))).Distinct().ToList();
        var smene = await db.RasporediRada.AsNoTracking()
            .Where(r => lekariIds.Contains(r.LekarID) && datumi.Contains(r.Datum) && r.Status == StatusSifarnika.Aktivan)
            .ToListAsync();

        // 4. Svaka stavka za sebe
        var stavke = new List<StavkaZakazivanja>();
        foreach (var (z, i) in sortirani.Select((z, i) => (z, i)))
        {
            if (!usluge.TryGetValue(z.UslugaId, out var usluga) || !usluga.JeAktivan)
                throw new DomainException($"Usluga (ID {z.UslugaId}) nije u ponudi.");
            if (!lekari.TryGetValue(z.LekarId, out var lekar) || !lekar.JeAktivan)
                throw new DomainException($"Lekar (ID {z.LekarId}) nije dostupan.");
            if (!lekar.ObavljaUslugu(usluga.ID))
                throw new DomainException($"Lekar {lekar.Ime} {lekar.Prezime} ne obavlja uslugu „{usluga.Naziv}“.");

            var kraj = z.Pocetak.AddMinutes(usluga.TrajanjeMin);
            var smena = smene.FirstOrDefault(s => s.LekarID == lekar.ID && s.Sadrzi(Vreme.ULokalno(z.Pocetak), Vreme.ULokalno(kraj)))
                        ?? throw new DomainException(
                            $"Lekar {lekar.Ime} {lekar.Prezime} ne radi u terminu {Vreme.ULokalno(z.Pocetak):dd.MM. HH:mm} ({usluga.Naziv}).");
            var cena = cenovnik.CenaZa(usluga.ID)
                       ?? throw new DomainException($"Usluga „{usluga.Naziv}“ nema cenu u važećem cenovniku.");

            stavke.Add(new StavkaZakazivanja
            {
                Rb = i + 1, UslugaID = usluga.ID, LekarID = lekar.ID, RasporedRadaID = smena.ID,
                Pocetak = z.Pocetak, Kraj = kraj, CenaRsd = cena
            });
        }

        // 5. Preklapanje unutar paketa (pacijent ne može biti na dva mesta, uz razmak za prelazak)
        var razmak = TimeSpan.FromMinutes(PoslovnaPravila.MinRazmakIzmedjuStavkiMin);
        for (var i = 1; i < stavke.Count; i++)
            if (stavke[i].Pocetak < stavke[i - 1].Kraj + razmak)
                throw new DomainException(
                    $"Termini {stavke[i - 1].Rb} i {stavke[i].Rb} se preklapaju ili između njih nema {PoslovnaPravila.MinRazmakIzmedjuStavkiMin} min razmaka.");

        // 6. Raspoloživost lekara i pacijenta u odnosu na DRUGA aktivna zakazivanja
        var od = stavke[0].Pocetak;
        var @do = stavke[^1].Kraj;
        var zauzeto = await db.StavkeZakazivanja.AsNoTracking()
            .Where(s => s.Zakazivanje.Status == StatusZakazivanja.Aktivno
                        && s.ZakazivanjeID != izuzmiZakazivanjeId
                        && (lekariIds.Contains(s.LekarID) || s.Zakazivanje.Pacijent.Jmbg == jmbgPacijenta)
                        && s.Pocetak < @do + razmak && s.Kraj + razmak > od)
            .Select(s => new { s.LekarID, s.Pocetak, s.Kraj, s.Zakazivanje.Pacijent.Jmbg })
            .ToListAsync();

        foreach (var s in stavke)
        {
            if (zauzeto.Any(z => z.LekarID == s.LekarID && s.PreklapaSe(z.Pocetak, z.Kraj)))
                throw new DomainException(
                    $"Termin {Vreme.ULokalno(s.Pocetak):dd.MM. HH:mm} kod lekara (ID {s.LekarID}) je u međuvremenu zauzet.");
            if (zauzeto.Any(z => z.Jmbg == jmbgPacijenta && s.PreklapaSe(z.Pocetak, z.Kraj, razmak)))
                throw new DomainException(
                    $"Pacijent već ima drugi zakazan pregled u terminu {Vreme.ULokalno(s.Pocetak):dd.MM. HH:mm}.");
        }

        return stavke;
    }

    /// <summary>Search: slobodni termini za uslugu na dan, grupisani po lekaru.</summary>
    public async Task<List<SlobodniTerminiLekaraDto>> SlobodniTermini(long uslugaId, DateOnly datum, DateTime sadaUtc)
    {
        var usluga = await db.Usluge.AsNoTracking()
            .FirstOrDefaultAsync(u => u.ID == uslugaId && u.Status == StatusSifarnika.Aktivan);
        if (usluga is null) return [];

        var smene = await db.RasporediRada.AsNoTracking().Include(r => r.Lekar)
            .Where(r => r.Datum == datum && r.Status == StatusSifarnika.Aktivan
                        && r.Lekar.Status == StatusSifarnika.Aktivan
                        && r.Lekar.LekarUsluge.Any(lu => lu.UslugaID == uslugaId))
            .ToListAsync();
        if (smene.Count == 0) return [];

        var lekariIds = smene.Select(s => s.LekarID).Distinct().ToList();
        var danOdUtc = UUtc(datum.ToDateTime(TimeOnly.MinValue));
        var danDoUtc = UUtc(datum.AddDays(1).ToDateTime(TimeOnly.MinValue));
        var zauzeto = await db.StavkeZakazivanja.AsNoTracking()
            .Where(s => lekariIds.Contains(s.LekarID) && s.Zakazivanje.Status == StatusZakazivanja.Aktivno
                        && s.Pocetak < danDoUtc && s.Kraj > danOdUtc)
            .Select(s => new { s.LekarID, s.Pocetak, s.Kraj })
            .ToListAsync();

        var najranije = sadaUtc.AddHours(PoslovnaPravila.MinSatiUnapred);
        var trajanje = TimeSpan.FromMinutes(usluga.TrajanjeMin);

        return smene
            .GroupBy(s => s.Lekar)
            .Select(g =>
            {
                var termini = new List<TerminDto>();
                foreach (var smena in g.OrderBy(s => s.VremeOd))
                {
                    var krajSmene = UUtc(datum.ToDateTime(smena.VremeDo));
                    for (var t = UUtc(datum.ToDateTime(smena.VremeOd)); t + trajanje <= krajSmene; t += KorakTermina)
                    {
                        var kraj = t + trajanje;
                        if (t < najranije) continue;
                        if (zauzeto.Any(z => z.LekarID == g.Key.ID && z.Pocetak < kraj && t < z.Kraj)) continue;
                        termini.Add(new TerminDto(t, kraj));
                    }
                }
                return new SlobodniTerminiLekaraDto(g.Key.ID, $"{g.Key.Ime} {g.Key.Prezime}", termini);
            })
            .Where(x => x.Termini.Count > 0)
            .OrderBy(x => x.Lekar)
            .ToList();
    }

    public Task<CenovnikUsluga?> VazeciCenovnik(DateOnly dan) =>
        db.Cenovnici.AsNoTracking().Include(c => c.Stavke)
            .Where(c => c.Status == StatusSifarnika.Aktivan && c.VaziOd <= dan && (c.VaziDo == null || c.VaziDo >= dan))
            .FirstOrDefaultAsync();

    /// <summary>Klijent šalje UTC („…Z“); vreme bez zone tumačimo kao lokalno vreme klinike.</summary>
    private static DateTime UUtc(DateTime t) => t.Kind switch
    {
        DateTimeKind.Utc => t,
        DateTimeKind.Local => t.ToUniversalTime(),
        _ => Vreme.UUtc(t)
    };
}
