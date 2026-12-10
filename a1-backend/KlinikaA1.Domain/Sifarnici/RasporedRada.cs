namespace KlinikaA1.Domain.Sifarnici;

/// <summary>
/// Jedna smena lekara jednog dana. Termini se ne čuvaju unapred:
/// slobodan termin je svaki interval unutar smene koji se ne preklapa sa postojećim stavkama.
/// </summary>
public class RasporedRada : Sifarnik
{
    public long LekarID { get; set; }
    public Lekar Lekar { get; set; } = null!;

    public DateOnly Datum { get; set; }
    public TimeOnly VremeOd { get; set; }
    public TimeOnly VremeDo { get; set; }

    /// <summary>Da li interval [od, do) (lokalno vreme klinike) u potpunosti upada u smenu.</summary>
    public bool Sadrzi(DateTime pocetakLokalno, DateTime krajLokalno) =>
        DateOnly.FromDateTime(pocetakLokalno) == Datum
        && DateOnly.FromDateTime(krajLokalno) == Datum
        && TimeOnly.FromDateTime(pocetakLokalno) >= VremeOd
        && TimeOnly.FromDateTime(krajLokalno) <= VremeDo;

    protected override void ProveriSpremnostZaAktivaciju()
    {
        if (VremeDo <= VremeOd)
            throw new DomainException("Kraj smene mora biti posle početka.");
    }

    protected override string NazivZaPoruke => $"Smena {Datum:dd.MM.yyyy} {VremeOd}-{VremeDo}";
}
