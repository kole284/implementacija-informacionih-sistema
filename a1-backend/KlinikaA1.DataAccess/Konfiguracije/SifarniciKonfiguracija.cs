using KlinikaA1.Domain.Sifarnici;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KlinikaA1.DataAccess.Konfiguracije;

public class UslugaKonfiguracija : IEntityTypeConfiguration<Usluga>
{
    public void Configure(EntityTypeBuilder<Usluga> b)
    {
        b.Property(x => x.Naziv).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Naziv).IsUnique();
        b.ToTable(t => t.HasCheckConstraint("CK_Usluga_Trajanje", "\"TrajanjeMin\" > 0"));
    }
}

public class LekarKonfiguracija : IEntityTypeConfiguration<Lekar>
{
    public void Configure(EntityTypeBuilder<Lekar> b)
    {
        b.Property(x => x.BrojLicence).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.BrojLicence).IsUnique();
        b.Property(x => x.Ime).HasMaxLength(50).IsRequired();
        b.Property(x => x.Prezime).HasMaxLength(50).IsRequired();
        b.Property(x => x.Email).HasMaxLength(100);
        b.Property(x => x.Telefon).HasMaxLength(30);
    }
}

public class LekarUslugaKonfiguracija : IEntityTypeConfiguration<LekarUsluga>
{
    public void Configure(EntityTypeBuilder<LekarUsluga> b)
    {
        b.HasKey(x => new { x.LekarID, x.UslugaID });
        b.HasOne(x => x.Lekar).WithMany(x => x.LekarUsluge).HasForeignKey(x => x.LekarID)
            .OnDelete(DeleteBehavior.Cascade); // veza se uređuje kroz formu lekara
        b.HasOne(x => x.Usluga).WithMany(x => x.LekarUsluge).HasForeignKey(x => x.UslugaID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RasporedRadaKonfiguracija : IEntityTypeConfiguration<RasporedRada>
{
    public void Configure(EntityTypeBuilder<RasporedRada> b)
    {
        b.HasOne(x => x.Lekar).WithMany(x => x.Smene).HasForeignKey(x => x.LekarID)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.LekarID, x.Datum });
        b.ToTable(t => t.HasCheckConstraint("CK_Smena_Vreme", "\"VremeDo\" > \"VremeOd\""));
    }
}

public class CenovnikKonfiguracija : IEntityTypeConfiguration<CenovnikUsluga>
{
    public void Configure(EntityTypeBuilder<CenovnikUsluga> b)
    {
        b.Property(x => x.Naziv).HasMaxLength(100).IsRequired();
        b.HasMany(x => x.Stavke).WithOne(x => x.Cenovnik).HasForeignKey(x => x.CenovnikID)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class StavkaCenovnikaKonfiguracija : IEntityTypeConfiguration<StavkaCenovnika>
{
    public void Configure(EntityTypeBuilder<StavkaCenovnika> b)
    {
        b.HasKey(x => new { x.CenovnikID, x.UslugaID });
        b.HasOne(x => x.Usluga).WithMany().HasForeignKey(x => x.UslugaID).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("CK_StavkaCenovnika_Cena", "\"CenaRsd\" > 0"));
    }
}

public class OsiguravajucaKucaKonfiguracija : IEntityTypeConfiguration<OsiguravajucaKuca>
{
    public void Configure(EntityTypeBuilder<OsiguravajucaKuca> b)
    {
        b.Property(x => x.Naziv).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Naziv).IsUnique();
        b.Property(x => x.Pib).HasMaxLength(9).IsFixedLength().IsRequired();
        b.HasIndex(x => x.Pib).IsUnique();
        b.Property(x => x.ProcenatPokrica).HasPrecision(5, 2);
        b.ToTable(t => t.HasCheckConstraint("CK_Osiguranje_Procenat",
            "\"ProcenatPokrica\" >= 0 AND \"ProcenatPokrica\" <= 100"));
    }
}

public class ValutaKonfiguracija : IEntityTypeConfiguration<Valuta>
{
    public void Configure(EntityTypeBuilder<Valuta> b)
    {
        b.Property(x => x.Kod).HasMaxLength(3).IsFixedLength().IsRequired();
        b.HasIndex(x => x.Kod).IsUnique();
        b.Property(x => x.Naziv).HasMaxLength(50).IsRequired();
        b.Property(x => x.Simbol).HasMaxLength(5);
    }
}
