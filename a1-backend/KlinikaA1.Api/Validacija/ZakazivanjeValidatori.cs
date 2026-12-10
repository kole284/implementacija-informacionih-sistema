using FluentValidation;
using KlinikaA1.Domain;
using KlinikaA1.Services.Interfaces.Zakazivanja;

namespace KlinikaA1.Api.Validacija;

/// <summary>
/// Podaci o pacijentu (* = obavezno): Ime*, Prezime*, JMBG*, Datum rođenja*, Email*, Potvrda email-a*,
/// Telefon*, Adresa. JMBG se proverava kontrolnom cifrom i mora se slagati sa datumom rođenja.
/// </summary>
public class PacijentZahtevValidator : AbstractValidator<PacijentZahtev>
{
    public PacijentZahtevValidator()
    {
        RuleFor(x => x.Ime).NotEmpty().WithMessage("Ime je obavezno.").MaximumLength(50)
            .Matches(@"^[\p{L} '\-]+$").WithMessage("Ime sme da sadrži samo slova.");
        RuleFor(x => x.Prezime).NotEmpty().WithMessage("Prezime je obavezno.").MaximumLength(50)
            .Matches(@"^[\p{L} '\-]+$").WithMessage("Prezime sme da sadrži samo slova.");
        RuleFor(x => x.DatumRodjenja)
            .LessThan(DateOnly.FromDateTime(DateTime.Today)).WithMessage("Datum rođenja mora biti u prošlosti.")
            .GreaterThan(new DateOnly(1900, 1, 1)).WithMessage("Datum rođenja nije ispravan.");
        RuleFor(x => x.Jmbg)
            .Matches(@"^\d{13}$").WithMessage("JMBG mora imati tačno 13 cifara.")
            .Must(Jmbg.KontrolnaCifraIspravna).WithMessage("JMBG nije ispravan (kontrolna cifra).");
        RuleFor(x => x).Must(x => Jmbg.SlazeSeSaDatumom(x.Jmbg, x.DatumRodjenja))
            .WithName("Jmbg").WithMessage("JMBG se ne slaže sa datumom rođenja.")
            .When(x => x.Jmbg is { Length: 13 } && x.Jmbg.All(char.IsDigit));
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email je obavezan.").MaximumLength(100)
            .EmailAddress().WithMessage("Email nije ispravan.");
        RuleFor(x => x.Telefon).NotEmpty().WithMessage("Telefon je obavezan.")
            .Matches(@"^\+?[0-9/\- ]{6,30}$").WithMessage("Telefon nije ispravan.");
        RuleFor(x => x.Adresa).MaximumLength(200);
    }
}

public class StavkaZahtevValidator : AbstractValidator<StavkaZahtev>
{
    public StavkaZahtevValidator()
    {
        RuleFor(x => x.UslugaId).GreaterThan(0).WithMessage("Usluga je obavezna.");
        RuleFor(x => x.LekarId).GreaterThan(0).WithMessage("Lekar je obavezan.");
        RuleFor(x => x.Pocetak).NotEmpty().WithMessage("Termin je obavezan.");
    }
}

public class ZakazivanjeZahtevValidator : AbstractValidator<ZakazivanjeZahtev>
{
    public ZakazivanjeZahtevValidator()
    {
        RuleFor(x => x.Pacijent).NotNull().SetValidator(new PacijentZahtevValidator());
        RuleFor(x => x.EmailPotvrda)
            .Must((z, potvrda) => string.Equals(z.Pacijent?.Email?.Trim(), potvrda?.Trim(), StringComparison.OrdinalIgnoreCase))
            .WithMessage("Potvrda email adrese se ne poklapa.");
        RuleFor(x => x.ValutaId).GreaterThan(0).WithMessage("Valuta je obavezna.");
        RuleFor(x => x.BrojPolise).NotEmpty().WithMessage("Broj polise je obavezan uz osiguravajuću kuću.")
            .MaximumLength(30).When(x => x.OsiguravajucaKucaId is not null);
        RuleFor(x => x.PromoKod).MaximumLength(12);
        RuleFor(x => x.Stavke).NotNull()
            .Must(s => s is { Count: >= PoslovnaPravila.MinStavkiUPaketu and <= PoslovnaPravila.MaxStavkiUPaketu })
            .WithMessage($"Custom paket mora imati od {PoslovnaPravila.MinStavkiUPaketu} do {PoslovnaPravila.MaxStavkiUPaketu} usluga.");
        RuleForEach(x => x.Stavke).SetValidator(new StavkaZahtevValidator());
    }
}

public class IzmenaZahtevValidator : AbstractValidator<IzmenaZahtev>
{
    public IzmenaZahtevValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("Email nije ispravan.");
        RuleFor(x => x.Stavke).NotNull()
            .Must(s => s is { Count: >= PoslovnaPravila.MinStavkiUPaketu and <= PoslovnaPravila.MaxStavkiUPaketu })
            .WithMessage($"Custom paket mora imati od {PoslovnaPravila.MinStavkiUPaketu} do {PoslovnaPravila.MaxStavkiUPaketu} usluga.");
        RuleForEach(x => x.Stavke).SetValidator(new StavkaZahtevValidator());
    }
}

/// <summary>Provera JMBG-a: kontrolna cifra (modul 11) i prvih 7 cifara = DDMMGGG.</summary>
public static class Jmbg
{
    private static readonly int[] Tezine = [7, 6, 5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    public static bool KontrolnaCifraIspravna(string? jmbg)
    {
        if (jmbg is not { Length: 13 } || !jmbg.All(char.IsDigit)) return false;
        var zbir = Tezine.Select((t, i) => t * (jmbg[i] - '0')).Sum();
        var kontrolna = 11 - zbir % 11;
        if (kontrolna > 9) kontrolna = 0;
        return kontrolna == jmbg[12] - '0';
    }

    public static bool SlazeSeSaDatumom(string jmbg, DateOnly datum)
    {
        var dan = int.Parse(jmbg[..2]);
        var mesec = int.Parse(jmbg[2..4]);
        var ggg = int.Parse(jmbg[4..7]);
        var godina = ggg >= 800 ? 1000 + ggg : 2000 + ggg; // 990 → 1990, 005 → 2005
        return datum.Day == dan && datum.Month == mesec && datum.Year == godina;
    }
}
