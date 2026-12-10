namespace KlinikaA1.Domain.Sifarnici;

public class CenovnikUsluga : Sifarnik
{
    public string Naziv { get; set; } = null!;
    public DateOnly VaziOd { get; set; }
    /// <summary>null = važi do daljeg.</summary>
    public DateOnly? VaziDo { get; set; }

    public List<StavkaCenovnika> Stavke { get; set; } = new();

    public bool VaziNaDan(DateOnly dan) => dan >= VaziOd && (VaziDo is null || dan <= VaziDo);

    public bool PreklapaSe(CenovnikUsluga drugi) =>
        VaziOd <= (drugi.VaziDo ?? DateOnly.MaxValue) && drugi.VaziOd <= (VaziDo ?? DateOnly.MaxValue);

    public decimal? CenaZa(long uslugaId) => Stavke.FirstOrDefault(s => s.UslugaID == uslugaId)?.CenaRsd;

    protected override void ProveriSpremnostZaAktivaciju()
    {
        if (Stavke.Count == 0)
            throw new DomainException("Cenovnik mora imati bar jednu stavku da bi bio aktiviran.");
        if (VaziDo is not null && VaziDo < VaziOd)
            throw new DomainException("Datum kraja važenja je pre datuma početka.");
    }

    protected override string NazivZaPoruke => $"Cenovnik „{Naziv}“";
}

public class StavkaCenovnika
{
    public long CenovnikID { get; set; }
    public CenovnikUsluga Cenovnik { get; set; } = null!;
    public long UslugaID { get; set; }
    public Usluga Usluga { get; set; } = null!;
    public decimal CenaRsd { get; set; }
}
