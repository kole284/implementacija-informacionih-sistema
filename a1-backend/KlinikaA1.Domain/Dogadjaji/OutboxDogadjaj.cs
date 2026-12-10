namespace KlinikaA1.Domain.Dogadjaji;

/// <summary>
/// Transakcioni outbox: događaj se upisuje u istoj transakciji kao i promena zakazivanja,
/// a poseban pozadinski proces ga objavljuje na Redis Stream za A2.
/// ID je ujedno ID poruke, pa A2 može da prepozna duplikat (idempotentna obrada).
/// </summary>
public class OutboxDogadjaj
{
    public Guid ID { get; set; } = Guid.NewGuid();
    public TipDogadjaja Tip { get; set; }
    public long ZakazivanjeID { get; set; }
    /// <summary>JSON sa podacima potrebnim za izveštaj.</summary>
    public string Payload { get; set; } = null!;
    public DateTime NastaloU { get; set; }
    /// <summary>null = još nije objavljen na queue.</summary>
    public DateTime? ObjavljenoU { get; set; }
}
