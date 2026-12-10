using KlinikaA1.Domain.Sifarnici;

namespace KlinikaA1.Domain.Zakazivanja;

/// <summary>
/// Zaglavlje zakazivanja custom paketa. Stavke su usluge koje je pacijent sam izabrao.
/// Prelazi stanja su isključivo kroz metode ove klase (vidi dijagram u docs/model-a1.md):
///   [*] → UObradi → Aktivno ⟲ Izmeni → Otkazano
///             ↘ Odbijeno
/// </summary>
public class Zakazivanje
{
    public long ID { get; set; }
    public string KodRezervacije { get; set; } = null!;

    public PodaciPacijenta Pacijent { get; set; } = new();

    public long? OsiguravajucaKucaID { get; set; }
    public OsiguravajucaKuca? OsiguravajucaKuca { get; set; }
    public string? BrojPolise { get; set; }

    // --- Obračun (snapshot u trenutku obračuna) ---
    public long ValutaID { get; set; }
    public Valuta Valuta { get; set; } = null!;
    public Obracun Obracun { get; set; } = new();

    public long? IskorisceniPromoKodID { get; set; }
    public PromoKod? IskorisceniPromoKod { get; set; }

    /// <summary>Promo-kod koji je nastao uz ovo zakazivanje (kad je postalo aktivno).</summary>
    public PromoKod? GenerisaniPromoKod { get; set; }

    // --- Stanje ---
    public StatusZakazivanja Status { get; private set; } = StatusZakazivanja.UObradi;
    public string? RazlogOdbijanja { get; private set; }
    public DateTime KreiranoU { get; set; }
    public DateTime? IzmenjenoU { get; private set; }
    public DateTime? OtkazanoU { get; private set; }

    /// <summary>Postgres xmin – optimistička konkurentnost pri izmeni.</summary>
    public uint Verzija { get; set; }

    public List<StavkaZakazivanja> Stavke { get; set; } = new();

    public DateTime PocetakPrveStavke => Stavke.Min(s => s.Pocetak);

    /// <summary>Izmena i otkazivanje: samo aktivno i najkasnije RokIzmeneSati pre prve stavke.</summary>
    public bool MozeSeMenjati(DateTime sadaUtc) =>
        Status == StatusZakazivanja.Aktivno
        && PocetakPrveStavke - sadaUtc >= TimeSpan.FromHours(PoslovnaPravila.RokIzmeneSati);

    // ------------------------------------------------------------------ prelazi

    /// <summary>UObradi → Aktivno. Poziva worker kad su sva pravila ispunjena.</summary>
    public void Aktiviraj(PromoKod generisaniPromoKod)
    {
        ZahtevajStatus(StatusZakazivanja.UObradi, "aktivirati");
        Status = StatusZakazivanja.Aktivno;
        GenerisaniPromoKod = generisaniPromoKod;
    }

    /// <summary>UObradi → Odbijeno. Poziva worker kad je neko pravilo prekršeno.</summary>
    public void Odbij(string razlog)
    {
        ZahtevajStatus(StatusZakazivanja.UObradi, "odbiti");
        Status = StatusZakazivanja.Odbijeno;
        RazlogOdbijanja = razlog;
    }

    /// <summary>Aktivno → Aktivno sa novim stavkama i novim obračunom.</summary>
    public void Izmeni(List<StavkaZakazivanja> noveStavke, Obracun noviObracun, DateTime sadaUtc)
    {
        ZahtevajIzmenljivost(sadaUtc, "izmeniti");
        Stavke.Clear();
        Stavke.AddRange(noveStavke);
        Obracun = noviObracun;
        IzmenjenoU = sadaUtc;
    }

    /// <summary>Aktivno → Otkazano. Generisani promo-kod postaje nevažeći ako nije iskorišćen.</summary>
    public void Otkazi(DateTime sadaUtc)
    {
        ZahtevajIzmenljivost(sadaUtc, "otkazati");
        Status = StatusZakazivanja.Otkazano;
        OtkazanoU = sadaUtc;
        GenerisaniPromoKod?.Ponisti();
    }

    private void ZahtevajStatus(StatusZakazivanja ocekivan, string radnja)
    {
        if (Status != ocekivan)
            throw new DomainException($"Zakazivanje u statusu {Status} nije moguće {radnja}.");
    }

    private void ZahtevajIzmenljivost(DateTime sadaUtc, string radnja)
    {
        ZahtevajStatus(StatusZakazivanja.Aktivno, radnja);
        if (!MozeSeMenjati(sadaUtc))
            throw new DomainException(
                $"Zakazivanje je moguće {radnja} najkasnije {PoslovnaPravila.RokIzmeneSati}h pre prvog termina.");
    }
}

/// <summary>Podaci o pacijentu (nema korisničkih naloga, pa se čuvaju uz zakazivanje).</summary>
public class PodaciPacijenta
{
    public string Ime { get; set; } = null!;
    public string Prezime { get; set; } = null!;
    public string Jmbg { get; set; } = null!;
    public DateOnly DatumRodjenja { get; set; }
    public string Email { get; set; } = null!;
    public string Telefon { get; set; } = null!;
    public string? Adresa { get; set; }
}

/// <summary>Obračun cene, zamrznut u trenutku kreiranja/izmene.</summary>
public class Obracun
{
    public decimal OsnovicaRsd { get; set; }
    public decimal PopustOsiguranjeRsd { get; set; }
    public decimal PopustPromoRsd { get; set; }
    public decimal UkupnoRsd { get; set; }
    /// <summary>Srednji kurs: koliko RSD vredi 1 jedinica izabrane valute.</summary>
    public decimal Kurs { get; set; } = 1m;
    public decimal UkupnoValuta { get; set; }
}
