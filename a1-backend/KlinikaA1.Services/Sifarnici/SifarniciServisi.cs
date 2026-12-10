using KlinikaA1.DataAccess;
using KlinikaA1.Domain;
using KlinikaA1.Domain.Sifarnici;
using KlinikaA1.Domain.Zakazivanja;
using KlinikaA1.Services.Interfaces.Kes;
using KlinikaA1.Services.Interfaces.Sifarnici;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA1.Services.Sifarnici;

// ============================================================================ Usluga
public class UslugaServis(Context db, ICacheService kes)
    : SifarnikServis<Usluga, UslugaDto, UslugaZahtev>(db, kes), IUslugaServis
{
    protected override string Naziv => "usluge";
    // DTO lekara i cenovnika sadrže naziv usluge
    protected override IEnumerable<string> ZavisniSifarnici => ["lekari", "cenovnici", "ponuda"];

    protected override UslugaDto Mapiraj(Usluga u) => new(u.ID, u.Naziv, u.Opis, u.TrajanjeMin, u.Status);

    protected override async Task Popuni(Usluga u, UslugaZahtev z)
    {
        var naziv = z.Naziv.Trim();
        await ZahtevajJedinstveno(Db.Usluge.Where(x => x.Naziv.ToLower() == naziv.ToLower()), u.ID,
            $"Usluga „{naziv}“ već postoji.");
        u.Naziv = naziv;
        u.Opis = z.Opis?.Trim();
        // Promena trajanja ne utiče na postojeća zakazivanja – stavka čuva svoj Kraj (snapshot)
        u.TrajanjeMin = z.TrajanjeMin;
    }
}

// ============================================================================ Lekar
public class LekarServis(Context db, ICacheService kes)
    : SifarnikServis<Lekar, LekarDto, LekarZahtev>(db, kes), ILekarServis
{
    protected override string Naziv => "lekari";
    protected override IEnumerable<string> ZavisniSifarnici => ["smene", "ponuda"];

    protected override IQueryable<Lekar> Upit => Db.Lekari
        .Include(x => x.LekarUsluge).ThenInclude(x => x.Usluga)
        .OrderBy(x => x.Prezime).ThenBy(x => x.Ime);

    protected override LekarDto Mapiraj(Lekar l) => new(l.ID, l.BrojLicence, l.Ime, l.Prezime, l.Email, l.Telefon,
        l.Status, l.LekarUsluge.Select(x => new UslugaUkratko(x.UslugaID, x.Usluga.Naziv)).OrderBy(x => x.Naziv).ToList());

    protected override async Task Popuni(Lekar l, LekarZahtev z)
    {
        var licenca = z.BrojLicence.Trim().ToUpperInvariant();
        await ZahtevajJedinstveno(Db.Lekari.Where(x => x.BrojLicence == licenca), l.ID,
            $"Lekar sa licencom {licenca} već postoji.");

        var uslugeIds = z.UslugeIds.Distinct().ToList();
        var postojece = await Db.Usluge.Where(x => uslugeIds.Contains(x.ID)).Select(x => x.ID).ToListAsync();
        var nepostojece = uslugeIds.Except(postojece).ToList();
        if (nepostojece.Count > 0)
            throw new DomainException($"Ne postoje usluge sa ID: {string.Join(", ", nepostojece)}.");
        if (l.JeAktivan && uslugeIds.Count == 0)
            throw new DomainException("Aktivan lekar mora da obavlja bar jednu uslugu.");

        l.BrojLicence = licenca;
        l.Ime = z.Ime.Trim();
        l.Prezime = z.Prezime.Trim();
        l.Email = z.Email?.Trim();
        l.Telefon = z.Telefon?.Trim();

        // Master-detail: uskladi listu usluga (ukloni višak, dodaj nove)
        l.LekarUsluge.RemoveAll(x => !uslugeIds.Contains(x.UslugaID));
        foreach (var id in uslugeIds.Where(id => l.LekarUsluge.All(x => x.UslugaID != id)))
            l.LekarUsluge.Add(new LekarUsluga { UslugaID = id });
    }
}

// ============================================================================ Raspored rada (smene)
public class RasporedRadaServis(Context db, ICacheService kes)
    : SifarnikServis<RasporedRada, RasporedRadaDto, RasporedRadaZahtev>(db, kes), IRasporedRadaServis
{
    private static readonly StatusZakazivanja[] ZauzimajuTermin = [StatusZakazivanja.UObradi, StatusZakazivanja.Aktivno];

    protected override string Naziv => "smene";

    protected override IQueryable<RasporedRada> Upit => Db.RasporediRada
        .Include(x => x.Lekar)
        .OrderBy(x => x.Datum).ThenBy(x => x.VremeOd).ThenBy(x => x.Lekar.Prezime);

    protected override RasporedRadaDto Mapiraj(RasporedRada r) => new(r.ID, r.LekarID,
        $"{r.Lekar.Ime} {r.Lekar.Prezime}", r.Datum, r.VremeOd, r.VremeDo, r.Status);

    protected override async Task Popuni(RasporedRada r, RasporedRadaZahtev z)
    {
        if (!await Db.Lekari.AnyAsync(x => x.ID == z.LekarId))
            throw new DomainException($"Lekar sa ID {z.LekarId} ne postoji.");

        // Smene istog lekara istog dana se ne preklapaju (pasivne se ne računaju)
        var preklapanje = await Db.RasporediRada.AnyAsync(x =>
            x.ID != r.ID && x.LekarID == z.LekarId && x.Datum == z.Datum && x.Status != StatusSifarnika.Pasivan
            && x.VremeOd < z.VremeDo && z.VremeOd < x.VremeDo);
        if (preklapanje)
            throw new DomainException("Lekar u tom periodu već ima smenu.");

        if (r.ID != 0)
        {
            // Izmena ne sme da „izbaci“ već zakazane preglede iz smene
            var stavke = await Db.StavkeZakazivanja
                .Where(s => s.RasporedRadaID == r.ID && ZauzimajuTermin.Contains(s.Zakazivanje.Status))
                .Select(s => new { s.Pocetak, s.Kraj })
                .ToListAsync();
            var novaSmena = new RasporedRada { Datum = z.Datum, VremeOd = z.VremeOd, VremeDo = z.VremeDo };
            if (stavke.Count > 0 && (z.LekarId != r.LekarID ||
                stavke.Any(s => !novaSmena.Sadrzi(Vreme.ULokalno(s.Pocetak), Vreme.ULokalno(s.Kraj)))))
                throw new DomainException(
                    $"U smeni postoje zakazani pregledi ({stavke.Count}) koji ne bi bili pokriveni izmenom.");
        }

        r.LekarID = z.LekarId;
        r.Datum = z.Datum;
        r.VremeOd = z.VremeOd;
        r.VremeDo = z.VremeDo;
    }

    protected override async Task PreAktivacije(RasporedRada r)
    {
        var lekar = await Db.Lekari.FindAsync(r.LekarID);
        if (lekar is not { JeAktivan: true })
            throw new DomainException("Smena može biti aktivirana samo za aktivnog lekara.");
    }
}

// ============================================================================ Cenovnik usluga
public class CenovnikServis(Context db, ICacheService kes)
    : SifarnikServis<CenovnikUsluga, CenovnikDto, CenovnikZahtev>(db, kes), ICenovnikServis
{
    protected override string Naziv => "cenovnici";
    protected override IEnumerable<string> ZavisniSifarnici => ["ponuda"];

    protected override IQueryable<CenovnikUsluga> Upit => Db.Cenovnici
        .Include(x => x.Stavke).ThenInclude(x => x.Usluga)
        .OrderByDescending(x => x.VaziOd);

    protected override CenovnikDto Mapiraj(CenovnikUsluga c) => new(c.ID, c.Naziv, c.VaziOd, c.VaziDo, c.Status,
        c.Stavke.OrderBy(s => s.Usluga.Naziv).Select(s => new StavkaCenovnikaDto(s.UslugaID, s.Usluga.Naziv, s.CenaRsd)).ToList());

    protected override async Task Popuni(CenovnikUsluga c, CenovnikZahtev z)
    {
        var uslugeIds = z.Stavke.Select(s => s.UslugaId).ToList();
        if (uslugeIds.Distinct().Count() != uslugeIds.Count)
            throw new DomainException("Ista usluga se ne sme pojaviti dva puta u cenovniku.");
        var postojece = await Db.Usluge.Where(x => uslugeIds.Contains(x.ID)).Select(x => x.ID).ToListAsync();
        var nepostojece = uslugeIds.Except(postojece).ToList();
        if (nepostojece.Count > 0)
            throw new DomainException($"Ne postoje usluge sa ID: {string.Join(", ", nepostojece)}.");

        c.Naziv = z.Naziv.Trim();
        c.VaziOd = z.VaziOd;
        c.VaziDo = z.VaziDo;

        // Izmena cena ne menja postojeća zakazivanja – stavka zakazivanja čuva svoju cenu (snapshot)
        c.Stavke.RemoveAll(s => !uslugeIds.Contains(s.UslugaID));
        foreach (var sz in z.Stavke)
        {
            var postojeca = c.Stavke.FirstOrDefault(s => s.UslugaID == sz.UslugaId);
            if (postojeca is null) c.Stavke.Add(new StavkaCenovnika { UslugaID = sz.UslugaId, CenaRsd = sz.CenaRsd });
            else postojeca.CenaRsd = sz.CenaRsd;
        }

        if (c.JeAktivan) await ProveriPreklapanje(c);
    }

    protected override Task PreAktivacije(CenovnikUsluga c) => ProveriPreklapanje(c);

    /// <summary>Za bilo koji datum važi najviše jedan aktivan cenovnik.</summary>
    private async Task ProveriPreklapanje(CenovnikUsluga c)
    {
        var aktivni = await Db.Cenovnici.AsNoTracking()
            .Where(x => x.ID != c.ID && x.Status == StatusSifarnika.Aktivan).ToListAsync();
        var sukob = aktivni.FirstOrDefault(c.PreklapaSe);
        if (sukob is not null)
            throw new DomainException($"Period važenja se preklapa sa aktivnim cenovnikom „{sukob.Naziv}“. " +
                                      "Prvo mu skratite važenje ili ga pasivizirajte.");
    }
}

// ============================================================================ Osiguravajuća kuća
public class OsiguravajucaKucaServis(Context db, ICacheService kes)
    : SifarnikServis<OsiguravajucaKuca, OsiguravajucaKucaDto, OsiguravajucaKucaZahtev>(db, kes), IOsiguravajucaKucaServis
{
    protected override string Naziv => "osiguranja";

    protected override IQueryable<OsiguravajucaKuca> Upit => Db.OsiguravajuceKuce.OrderBy(x => x.Naziv);

    protected override OsiguravajucaKucaDto Mapiraj(OsiguravajucaKuca o) =>
        new(o.ID, o.Naziv, o.Pib, o.ProcenatPokrica, o.Status);

    protected override async Task Popuni(OsiguravajucaKuca o, OsiguravajucaKucaZahtev z)
    {
        var naziv = z.Naziv.Trim();
        await ZahtevajJedinstveno(Db.OsiguravajuceKuce.Where(x => x.Naziv.ToLower() == naziv.ToLower()), o.ID,
            $"Osiguravajuća kuća „{naziv}“ već postoji.");
        await ZahtevajJedinstveno(Db.OsiguravajuceKuce.Where(x => x.Pib == z.Pib), o.ID,
            $"Osiguravajuća kuća sa PIB-om {z.Pib} već postoji.");
        o.Naziv = naziv;
        o.Pib = z.Pib;
        o.ProcenatPokrica = z.ProcenatPokrica;
    }
}

// ============================================================================ Valuta
public class ValutaServis(Context db, ICacheService kes)
    : SifarnikServis<Valuta, ValutaDto, ValutaZahtev>(db, kes), IValutaServis
{
    protected override string Naziv => "valute";

    protected override IQueryable<Valuta> Upit => Db.Valute.OrderBy(x => x.Kod);

    protected override ValutaDto Mapiraj(Valuta v) => new(v.ID, v.Kod, v.Naziv, v.Simbol, v.Status);

    protected override async Task Popuni(Valuta v, ValutaZahtev z)
    {
        var kod = z.Kod.Trim().ToUpperInvariant();
        if (v.JeBazna && kod != Valuta.BaznaValuta)
            throw new DomainException("Oznaka bazne valute (RSD) se ne može menjati.");
        await ZahtevajJedinstveno(Db.Valute.Where(x => x.Kod == kod), v.ID, $"Valuta {kod} već postoji.");
        v.Kod = kod;
        v.Naziv = z.Naziv.Trim();
        v.Simbol = z.Simbol?.Trim();
    }

    protected override Task PrePasivizacije(Valuta v) =>
        v.JeBazna ? throw new DomainException("Bazna valuta (RSD) ne može biti pasivizirana.") : Task.CompletedTask;
}
