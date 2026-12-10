namespace KlinikaA1.Domain.Sifarnici;

public class OsiguravajucaKuca : Sifarnik
{
    public string Naziv { get; set; } = null!;
    public string Pib { get; set; } = null!;
    /// <summary>Procenat cene (0–100) koji pokriva osiguravajuća kuća.</summary>
    public decimal ProcenatPokrica { get; set; }

    protected override string NazivZaPoruke => $"Osiguravajuća kuća „{Naziv}“";
}
