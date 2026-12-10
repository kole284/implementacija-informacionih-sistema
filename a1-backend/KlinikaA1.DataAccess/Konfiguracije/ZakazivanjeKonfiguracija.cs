using KlinikaA1.Domain.Dogadjaji;
using KlinikaA1.Domain.Zakazivanja;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KlinikaA1.DataAccess.Konfiguracije;

public class ZakazivanjeKonfiguracija : IEntityTypeConfiguration<Zakazivanje>
{
    public void Configure(EntityTypeBuilder<Zakazivanje> b)
    {
        b.Property(x => x.KodRezervacije).HasMaxLength(10).IsRequired();
        b.HasIndex(x => x.KodRezervacije).IsUnique();

        // Complex type: kolone Pacijent_Ime, Pacijent_Email… u istoj tabeli (nema posebne tabele pacijenata)
        b.ComplexProperty(x => x.Pacijent, p =>
        {
            p.Property(x => x.Ime).HasMaxLength(50).IsRequired();
            p.Property(x => x.Prezime).HasMaxLength(50).IsRequired();
            p.Property(x => x.Jmbg).HasMaxLength(13).IsFixedLength().IsRequired();
            p.Property(x => x.Email).HasMaxLength(100).IsRequired();
            p.Property(x => x.Telefon).HasMaxLength(30).IsRequired();
            p.Property(x => x.Adresa).HasMaxLength(200);
        });

        b.ComplexProperty(x => x.Obracun, o =>
        {
            o.Property(x => x.Kurs).HasPrecision(12, 6);
        });

        b.Property(x => x.BrojPolise).HasMaxLength(30);

        b.HasOne(x => x.OsiguravajucaKuca).WithMany().HasForeignKey(x => x.OsiguravajucaKucaID)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Valuta).WithMany().HasForeignKey(x => x.ValutaID)
            .OnDelete(DeleteBehavior.Restrict);

        // Iskorišćen promo-kod (više-prema-jedan, jer odbijena zakazivanja ga ne troše)
        b.HasOne(x => x.IskorisceniPromoKod).WithMany().HasForeignKey(x => x.IskorisceniPromoKodID)
            .OnDelete(DeleteBehavior.Restrict);

        // Generisan promo-kod (jedan-prema-jedan, FK je na strani PromoKod)
        b.HasOne(x => x.GenerisaniPromoKod).WithOne(x => x.GenerisanZaZakazivanje)
            .HasForeignKey<PromoKod>(x => x.GenerisanZaZakazivanjeID)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Stavke).WithOne(x => x.Zakazivanje).HasForeignKey(x => x.ZakazivanjeID)
            .OnDelete(DeleteBehavior.Cascade);

        // Postgres sistemska kolona xmin kao token konkurentnosti
        b.Property(x => x.Verzija).IsRowVersion();

        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.KreiranoU);
    }
}

public class StavkaZakazivanjaKonfiguracija : IEntityTypeConfiguration<StavkaZakazivanja>
{
    public void Configure(EntityTypeBuilder<StavkaZakazivanja> b)
    {
        b.HasOne(x => x.Usluga).WithMany().HasForeignKey(x => x.UslugaID).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Lekar).WithMany().HasForeignKey(x => x.LekarID).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.RasporedRada).WithMany().HasForeignKey(x => x.RasporedRadaID)
            .OnDelete(DeleteBehavior.Restrict);

        // Najčešći upit: „da li lekar X ima nešto u intervalu [od, do)“
        b.HasIndex(x => new { x.LekarID, x.Pocetak });
        b.HasIndex(x => new { x.ZakazivanjeID, x.Rb }).IsUnique();
        b.ToTable(t => t.HasCheckConstraint("CK_Stavka_Interval", "\"Kraj\" > \"Pocetak\""));
    }
}

public class PromoKodKonfiguracija : IEntityTypeConfiguration<PromoKod>
{
    public void Configure(EntityTypeBuilder<PromoKod> b)
    {
        b.Property(x => x.Kod).HasMaxLength(12).IsRequired();
        b.HasIndex(x => x.Kod).IsUnique();
        b.Property(x => x.ProcenatPopusta).HasPrecision(5, 2);
    }
}

public class OutboxKonfiguracija : IEntityTypeConfiguration<OutboxDogadjaj>
{
    public void Configure(EntityTypeBuilder<OutboxDogadjaj> b)
    {
        b.ToTable("Outbox");
        b.Property(x => x.Payload).HasColumnType("jsonb");
        // Delimični indeks: publisher stalno traži neobjavljene, a njih je malo
        b.HasIndex(x => x.NastaloU).HasFilter("\"ObjavljenoU\" IS NULL");
    }
}
