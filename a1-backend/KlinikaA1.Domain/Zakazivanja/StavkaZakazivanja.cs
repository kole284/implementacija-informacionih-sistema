using KlinikaA1.Domain.Sifarnici;

namespace KlinikaA1.Domain.Zakazivanja;

/// <summary>Jedna usluga u custom paketu: kod kog lekara, u kojoj smeni i kada.</summary>
public class StavkaZakazivanja
{
    public long ID { get; set; }
    public long ZakazivanjeID { get; set; }
    public Zakazivanje Zakazivanje { get; set; } = null!;

    public int Rb { get; set; }

    public long UslugaID { get; set; }
    public Usluga Usluga { get; set; } = null!;
    public long LekarID { get; set; }
    public Lekar Lekar { get; set; } = null!;
    public long RasporedRadaID { get; set; }
    public RasporedRada RasporedRada { get; set; } = null!;

    public DateTime Pocetak { get; set; }
    /// <summary>Pocetak + trajanje usluge u trenutku zakazivanja (snapshot).</summary>
    public DateTime Kraj { get; set; }

    /// <summary>Cena iz cenovnika važećeg u trenutku obračuna (snapshot).</summary>
    public decimal CenaRsd { get; set; }

    /// <summary>Poluotvoreni intervali [Pocetak, Kraj) – stavka koja počinje tačno kad druga završi se ne preklapa.</summary>
    public bool PreklapaSe(DateTime pocetak, DateTime kraj, TimeSpan razmak = default) =>
        Pocetak < kraj + razmak && pocetak < Kraj + razmak;
}
