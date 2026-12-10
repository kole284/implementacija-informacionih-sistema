namespace KlinikaA1.Domain.Sifarnici;

public class Valuta : Sifarnik
{
    public const string BaznaValuta = "RSD";

    /// <summary>ISO 4217 oznaka (RSD, EUR, USD…).</summary>
    public string Kod { get; set; } = null!;
    public string Naziv { get; set; } = null!;
    public string? Simbol { get; set; }

    public bool JeBazna => Kod == BaznaValuta;

    protected override string NazivZaPoruke => $"Valuta {Kod}";
}
