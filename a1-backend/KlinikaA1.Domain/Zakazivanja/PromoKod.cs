namespace KlinikaA1.Domain.Zakazivanja;

/// <summary>
/// Promo-kod koji nastaje kad zakazivanje postane aktivno i daje popust na sledeće zakazivanje.
/// Vazeci → Iskoriscen (beleži se trenutak) ili Vazeci → Nevazeci (otkazano zakazivanje).
/// </summary>
public class PromoKod
{
    public long ID { get; set; }
    public string Kod { get; set; } = null!;
    public decimal ProcenatPopusta { get; set; }

    public long GenerisanZaZakazivanjeID { get; set; }
    public Zakazivanje GenerisanZaZakazivanje { get; set; } = null!;

    public StatusPromoKoda Status { get; private set; } = StatusPromoKoda.Vazeci;
    public DateTime VaziDo { get; set; }
    public DateTime? IskoriscenU { get; private set; }

    public bool MozeSeIskoristiti(DateTime sadaUtc) => Status == StatusPromoKoda.Vazeci && sadaUtc <= VaziDo;

    public void Iskoristi(DateTime sadaUtc)
    {
        if (!MozeSeIskoristiti(sadaUtc))
            throw new DomainException("Promo-kod nije važeći ili je istekao.");
        Status = StatusPromoKoda.Iskoriscen;
        IskoriscenU = sadaUtc;
    }

    /// <summary>Poziva se pri otkazivanju zakazivanja; iskorišćen kod ostaje iskorišćen.</summary>
    public void Ponisti()
    {
        if (Status == StatusPromoKoda.Vazeci)
            Status = StatusPromoKoda.Nevazeci;
    }
}
