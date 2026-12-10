using Microsoft.EntityFrameworkCore;

namespace KlinikaA2.Api.Podaci;

/// <summary>
/// Read model (CQRS): jedan red po zakazivanju iz A1, samo sa podacima potrebnim za izveštaje.
/// Nema stavki, pacijenta ni šifarnika – A2 ne zna ništa o domenu A1 osim onoga što stigne kroz događaje.
/// </summary>
public class ZakazivanjeIzvestaj
{
    /// <summary>ID iz A1 (ne generiše ga A2).</summary>
    public long ZakazivanjeId { get; set; }
    public string KodRezervacije { get; set; } = null!;
    /// <summary>Aktivno ili Otkazano (odbijena zakazivanja ne proizvode događaje).</summary>
    public string Status { get; set; } = null!;
    public DateOnly DatumZakazivanja { get; set; }
    public DateOnly? DatumPrvogTermina { get; set; }
    public int BrojUsluga { get; set; }
    public decimal UkupnoRsd { get; set; }
    public bool SaOsiguranjem { get; set; }
    public int BrojIzmena { get; set; }
    public DateOnly? DatumOtkazivanja { get; set; }
    /// <summary>Vreme poslednjeg primenjenog događaja – zaštita od starijeg događaja koji stigne kasnije.</summary>
    public DateTime PoslednjiDogadjajU { get; set; }
}

/// <summary>
/// Evidencija obrađenih događaja (po ID-u iz A1 outbox-a). A1 garantuje isporuku „bar jednom“,
/// pa isti događaj može stići više puta – upis ovde je u istoj transakciji kao i izmena read modela.
/// </summary>
public class ObradjeniDogadjaj
{
    public Guid Id { get; set; }
    public string Tip { get; set; } = null!;
    public DateTime ObradjenU { get; set; }
}

public class A2Context(DbContextOptions<A2Context> options) : DbContext(options)
{
    public DbSet<ZakazivanjeIzvestaj> Zakazivanja => Set<ZakazivanjeIzvestaj>();
    public DbSet<ObradjeniDogadjaj> ObradjeniDogadjaji => Set<ObradjeniDogadjaj>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<ZakazivanjeIzvestaj>(b =>
        {
            b.HasKey(x => x.ZakazivanjeId);
            b.Property(x => x.ZakazivanjeId).ValueGeneratedNever();
            b.Property(x => x.KodRezervacije).HasMaxLength(10);
            b.Property(x => x.Status).HasMaxLength(20);
            b.Property(x => x.UkupnoRsd).HasPrecision(12, 2);
            // Izveštaj grupiše po ova dva datuma
            b.HasIndex(x => x.DatumZakazivanja);
            b.HasIndex(x => x.DatumPrvogTermina);
        });

        mb.Entity<ObradjeniDogadjaj>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Tip).HasMaxLength(50);
        });
    }
}
