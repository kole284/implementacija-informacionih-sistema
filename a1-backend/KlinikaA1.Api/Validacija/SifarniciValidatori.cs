using FluentValidation;
using KlinikaA1.Services.Interfaces.Sifarnici;

namespace KlinikaA1.Api.Validacija;

// Validatori proveravaju FORMAT ulaza (obavezno, dužina, opseg).
// Poslovna pravila koja traže bazu (jedinstvenost, preklapanja) su u servisima.

public class UslugaZahtevValidator : AbstractValidator<UslugaZahtev>
{
    public UslugaZahtevValidator()
    {
        RuleFor(x => x.Naziv).NotEmpty().WithMessage("Naziv je obavezan.").MaximumLength(100);
        RuleFor(x => x.TrajanjeMin)
            .InclusiveBetween(5, 240).WithMessage("Trajanje mora biti između 5 i 240 minuta.")
            .Must(x => x % 5 == 0).WithMessage("Trajanje mora biti deljivo sa 5 minuta.");
    }
}

public class LekarZahtevValidator : AbstractValidator<LekarZahtev>
{
    public LekarZahtevValidator()
    {
        RuleFor(x => x.BrojLicence).NotEmpty().WithMessage("Broj licence je obavezan.").MaximumLength(20);
        RuleFor(x => x.Ime).NotEmpty().WithMessage("Ime je obavezno.").MaximumLength(50);
        RuleFor(x => x.Prezime).NotEmpty().WithMessage("Prezime je obavezno.").MaximumLength(50);
        RuleFor(x => x.Email).EmailAddress().WithMessage("Email nije ispravan.").MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Telefon).Matches(@"^[0-9+/\- ]{6,30}$").WithMessage("Telefon nije ispravan.")
            .When(x => !string.IsNullOrWhiteSpace(x.Telefon));
        RuleFor(x => x.UslugeIds).NotNull();
    }
}

public class RasporedRadaZahtevValidator : AbstractValidator<RasporedRadaZahtev>
{
    public RasporedRadaZahtevValidator()
    {
        RuleFor(x => x.LekarId).GreaterThan(0).WithMessage("Lekar je obavezan.");
        RuleFor(x => x.VremeDo).GreaterThan(x => x.VremeOd).WithMessage("Kraj smene mora biti posle početka.");
        RuleFor(x => x).Must(x => (x.VremeDo - x.VremeOd) <= TimeSpan.FromHours(12))
            .WithName("Smena").WithMessage("Smena ne može trajati duže od 12 sati.");
    }
}

public class CenovnikZahtevValidator : AbstractValidator<CenovnikZahtev>
{
    public CenovnikZahtevValidator()
    {
        RuleFor(x => x.Naziv).NotEmpty().WithMessage("Naziv je obavezan.").MaximumLength(100);
        RuleFor(x => x.VaziDo).GreaterThanOrEqualTo(x => x.VaziOd)
            .WithMessage("Kraj važenja ne može biti pre početka.").When(x => x.VaziDo is not null);
        RuleFor(x => x.Stavke).NotNull();
        RuleForEach(x => x.Stavke).ChildRules(s =>
        {
            s.RuleFor(x => x.UslugaId).GreaterThan(0);
            s.RuleFor(x => x.CenaRsd).GreaterThan(0).WithMessage("Cena mora biti veća od 0.");
        });
    }
}

public class OsiguravajucaKucaZahtevValidator : AbstractValidator<OsiguravajucaKucaZahtev>
{
    public OsiguravajucaKucaZahtevValidator()
    {
        RuleFor(x => x.Naziv).NotEmpty().WithMessage("Naziv je obavezan.").MaximumLength(100);
        RuleFor(x => x.Pib).Matches(@"^\d{9}$").WithMessage("PIB mora imati tačno 9 cifara.");
        RuleFor(x => x.ProcenatPokrica).InclusiveBetween(0, 100)
            .WithMessage("Procenat pokrića mora biti između 0 i 100.");
    }
}

public class ValutaZahtevValidator : AbstractValidator<ValutaZahtev>
{
    public ValutaZahtevValidator()
    {
        RuleFor(x => x.Kod).Matches("^[A-Za-z]{3}$").WithMessage("Oznaka valute mora imati 3 slova (ISO 4217).");
        RuleFor(x => x.Naziv).NotEmpty().WithMessage("Naziv je obavezan.").MaximumLength(50);
        RuleFor(x => x.Simbol).MaximumLength(5);
    }
}
