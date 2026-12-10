namespace KlinikaA1.Domain.Sifarnici;

public class Lekar : Sifarnik
{
    public string BrojLicence { get; set; } = null!;
    public string Ime { get; set; } = null!;
    public string Prezime { get; set; } = null!;
    public string? Email { get; set; }
    public string? Telefon { get; set; }

    /// <summary>Usluge koje lekar obavlja (master-detail u CRU formi lekara).</summary>
    public List<LekarUsluga> LekarUsluge { get; set; } = new();
    public List<RasporedRada> Smene { get; set; } = new();

    public bool ObavljaUslugu(long uslugaId) => LekarUsluge.Any(x => x.UslugaID == uslugaId);

    protected override void ProveriSpremnostZaAktivaciju()
    {
        if (LekarUsluge.Count == 0)
            throw new DomainException("Lekar mora da obavlja bar jednu uslugu da bi bio aktiviran.");
    }

    protected override string NazivZaPoruke => $"Lekar {Ime} {Prezime}";
}

/// <summary>Veza više-više: koje usluge lekar obavlja.</summary>
public class LekarUsluga
{
    public long LekarID { get; set; }
    public Lekar Lekar { get; set; } = null!;
    public long UslugaID { get; set; }
    public Usluga Usluga { get; set; } = null!;
}
