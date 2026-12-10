namespace KlinikaA1.Domain.Sifarnici;

public class Usluga : Sifarnik
{
    public string Naziv { get; set; } = null!;
    public string? Opis { get; set; }
    public int TrajanjeMin { get; set; }

    public List<LekarUsluga> LekarUsluge { get; set; } = new();

    protected override string NazivZaPoruke => $"Usluga „{Naziv}“";
}
