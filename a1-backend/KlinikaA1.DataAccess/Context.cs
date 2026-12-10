using KlinikaA1.Domain.Dogadjaji;
using KlinikaA1.Domain.Sifarnici;
using KlinikaA1.Domain.Zakazivanja;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA1.DataAccess;

public class Context(DbContextOptions<Context> options) : DbContext(options)
{
    // Šifarnici
    public DbSet<Usluga> Usluge => Set<Usluga>();
    public DbSet<Lekar> Lekari => Set<Lekar>();
    public DbSet<LekarUsluga> LekarUsluge => Set<LekarUsluga>();
    public DbSet<RasporedRada> RasporediRada => Set<RasporedRada>();
    public DbSet<CenovnikUsluga> Cenovnici => Set<CenovnikUsluga>();
    public DbSet<StavkaCenovnika> StavkeCenovnika => Set<StavkaCenovnika>();
    public DbSet<OsiguravajucaKuca> OsiguravajuceKuce => Set<OsiguravajucaKuca>();
    public DbSet<Valuta> Valute => Set<Valuta>();

    // Ključni objekat
    public DbSet<Zakazivanje> Zakazivanja => Set<Zakazivanje>();
    public DbSet<StavkaZakazivanja> StavkeZakazivanja => Set<StavkaZakazivanja>();
    public DbSet<PromoKod> PromoKodovi => Set<PromoKod>();

    // Događaji
    public DbSet<OutboxDogadjaj> Outbox => Set<OutboxDogadjaj>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Učitava sve IEntityTypeConfiguration klase iz foldera Konfiguracije
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(Context).Assembly);
        PocetniPodaci.Seed(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Svi enumi se čuvaju kao tekst – čitljivo u bazi i otporno na promenu redosleda vrednosti
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
        // Novac: numeric(12,2) svuda gde nije drugačije rečeno
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
    }
}
