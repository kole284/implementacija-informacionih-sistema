using System.Security.Cryptography;
using System.Text.Json;
using KlinikaA1.Domain;
using KlinikaA1.Domain.Dogadjaji;
using KlinikaA1.Domain.Zakazivanja;

namespace KlinikaA1.Services.Zakazivanja;

/// <summary>
/// Obračun cene custom paketa. Redosled: osnovica → popust osiguranja → promo popust (na ostatak) → valuta.
/// Promo se računa na iznos POSLE osiguranja, da zbir popusta nikad ne bi prešao osnovicu.
/// </summary>
public static class KalkulatorCene
{
    public static Obracun Izracunaj(IEnumerable<StavkaZakazivanja> stavke, decimal procenatOsiguranja,
        decimal procenatPromo, decimal kurs)
    {
        var osnovica = stavke.Sum(s => s.CenaRsd);
        var popustOsiguranje = Zaokruzi(osnovica * procenatOsiguranja / 100m);
        var popustPromo = Zaokruzi((osnovica - popustOsiguranje) * procenatPromo / 100m);
        var ukupno = osnovica - popustOsiguranje - popustPromo;
        return new Obracun
        {
            OsnovicaRsd = osnovica,
            PopustOsiguranjeRsd = popustOsiguranje,
            PopustPromoRsd = popustPromo,
            UkupnoRsd = ukupno,
            Kurs = kurs,
            UkupnoValuta = Zaokruzi(ukupno / kurs)
        };
    }

    private static decimal Zaokruzi(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);
}

/// <summary>Nasumični kodovi. Abeceda bez sličnih znakova (0/O, 1/I/L), da se lako prepišu.</summary>
public static class GeneratorKoda
{
    private const string Abeceda = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    /// <summary>Kod rezervacije, npr. K7QX-92MD (31^8 ≈ 850 milijardi kombinacija).</summary>
    public static string KodRezervacije()
    {
        var s = RandomNumberGenerator.GetString(Abeceda, 8);
        return $"{s[..4]}-{s[4..]}";
    }

    public static string PromoKod() => "PROMO-" + RandomNumberGenerator.GetString(Abeceda, 6);
}

/// <summary>Pravi zapis za outbox sa podacima koje A2 koristi za izveštaj.</summary>
public static class OutboxFabrika
{
    public static OutboxDogadjaj Napravi(TipDogadjaja tip, Zakazivanje z, DateTime sadaUtc) => new()
    {
        Tip = tip,
        ZakazivanjeID = z.ID,
        NastaloU = sadaUtc,
        Payload = JsonSerializer.Serialize(new
        {
            z.KodRezervacije,
            Status = z.Status.ToString(),
            DatumZakazivanja = DateOnly.FromDateTime(Vreme.ULokalno(z.KreiranoU)),
            PrviTermin = z.Stavke.Count > 0 ? Vreme.ULokalno(z.PocetakPrveStavke) : (DateTime?)null,
            BrojUsluga = z.Stavke.Count,
            z.Obracun.UkupnoRsd,
            Usluge = z.Stavke.Select(s => s.UslugaID).ToList(),
            SaOsiguranjem = z.OsiguravajucaKucaID is not null
        })
    };
}
