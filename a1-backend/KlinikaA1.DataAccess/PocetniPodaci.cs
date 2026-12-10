using KlinikaA1.Domain;
using KlinikaA1.Domain.Sifarnici;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA1.DataAccess;

/// <summary>
/// Statični početni podaci šifarnika, ulaze u migraciju (HasData).
/// Koriste se anonimni objekti jer je Status u domenu `private set` (menja se samo kroz Aktiviraj/Pasiviraj).
/// Imena lekara i kuća su izmišljena.
/// Smene (RasporedRada) zavise od današnjeg datuma, pa ih pravi <see cref="RazvojniPodaci"/> pri pokretanju.
/// </summary>
internal static class PocetniPodaci
{
    private const StatusSifarnika A = StatusSifarnika.Aktivan;
    private const StatusSifarnika U = StatusSifarnika.UObradi;
    private const StatusSifarnika P = StatusSifarnika.Pasivan;

    public static void Seed(ModelBuilder mb)
    {
        mb.Entity<Usluga>().HasData(
            new { ID = 1L, Naziv = "Opšti pregled", Opis = "Pregled lekara opšte prakse", TrajanjeMin = 30, Status = A },
            new { ID = 2L, Naziv = "Krvna slika (KKS)", Opis = "Kompletna krvna slika", TrajanjeMin = 15, Status = A },
            new { ID = 3L, Naziv = "EKG", Opis = "Elektrokardiogram", TrajanjeMin = 20, Status = A },
            new { ID = 4L, Naziv = "Ultrazvuk abdomena", Opis = (string?)null, TrajanjeMin = 30, Status = A },
            new { ID = 5L, Naziv = "Kardiološki pregled", Opis = (string?)null, TrajanjeMin = 30, Status = A },
            new { ID = 6L, Naziv = "Dermatološki pregled", Opis = (string?)null, TrajanjeMin = 20, Status = A },
            new { ID = 7L, Naziv = "Oftalmološki pregled", Opis = (string?)null, TrajanjeMin = 30, Status = A },
            new { ID = 8L, Naziv = "Rendgen pluća", Opis = (string?)null, TrajanjeMin = 15, Status = A },
            new { ID = 9L, Naziv = "Holter pritiska", Opis = "24h merenje pritiska", TrajanjeMin = 15, Status = U },
            new { ID = 10L, Naziv = "Spirometrija", Opis = "Ukinuta usluga", TrajanjeMin = 20, Status = P }
        );

        mb.Entity<Lekar>().HasData(
            new { ID = 1L, BrojLicence = "LK-100231", Ime = "Marko", Prezime = "Pavić", Email = "m.pavic@klinika.test", Telefon = "011/100-201", Status = A },
            new { ID = 2L, BrojLicence = "LK-100232", Ime = "Jelena", Prezime = "Ristić", Email = "j.ristic@klinika.test", Telefon = "011/100-202", Status = A },
            new { ID = 3L, BrojLicence = "LK-100233", Ime = "Stefan", Prezime = "Lazić", Email = "s.lazic@klinika.test", Telefon = "011/100-203", Status = A },
            new { ID = 4L, BrojLicence = "LK-100234", Ime = "Ana", Prezime = "Vuković", Email = "a.vukovic@klinika.test", Telefon = "011/100-204", Status = A },
            new { ID = 5L, BrojLicence = "LK-100235", Ime = "Milica", Prezime = "Tomić", Email = "m.tomic@klinika.test", Telefon = "011/100-205", Status = A },
            new { ID = 6L, BrojLicence = "LK-100236", Ime = "Nikola", Prezime = "Savić", Email = "n.savic@klinika.test", Telefon = (string?)null, Status = U }
        );

        mb.Entity<LekarUsluga>().HasData(
            new LekarUsluga { LekarID = 1, UslugaID = 1 }, new LekarUsluga { LekarID = 1, UslugaID = 3 }, new LekarUsluga { LekarID = 1, UslugaID = 5 },
            new LekarUsluga { LekarID = 2, UslugaID = 1 }, new LekarUsluga { LekarID = 2, UslugaID = 6 },
            new LekarUsluga { LekarID = 3, UslugaID = 4 }, new LekarUsluga { LekarID = 3, UslugaID = 8 },
            new LekarUsluga { LekarID = 4, UslugaID = 7 },
            new LekarUsluga { LekarID = 5, UslugaID = 2 }, new LekarUsluga { LekarID = 5, UslugaID = 3 },
            new LekarUsluga { LekarID = 6, UslugaID = 1 }
        );

        mb.Entity<CenovnikUsluga>().HasData(
            new { ID = 1L, Naziv = "Cenovnik 2025", VaziOd = new DateOnly(2025, 1, 1), VaziDo = (DateOnly?)new DateOnly(2025, 12, 31), Status = P },
            new { ID = 2L, Naziv = "Cenovnik 2026", VaziOd = new DateOnly(2026, 1, 1), VaziDo = (DateOnly?)null, Status = A }
        );

        decimal[] cene2025 = [3000, 1000, 2200, 4000, 4500, 3300, 3500, 2500];
        decimal[] cene2026 = [3500, 1200, 2500, 4500, 5000, 3800, 4000, 2800];
        mb.Entity<StavkaCenovnika>().HasData(
            cene2025.Select((c, i) => new StavkaCenovnika { CenovnikID = 1, UslugaID = i + 1, CenaRsd = c })
                .Concat(cene2026.Select((c, i) => new StavkaCenovnika { CenovnikID = 2, UslugaID = i + 1, CenaRsd = c }))
                .ToArray()
        );

        mb.Entity<OsiguravajucaKuca>().HasData(
            new { ID = 1L, Naziv = "Zdravlje Plus osiguranje", Pib = "100000011", ProcenatPokrica = 20m, Status = A },
            new { ID = 2L, Naziv = "Medika osiguranje", Pib = "100000022", ProcenatPokrica = 35m, Status = A },
            new { ID = 3L, Naziv = "Sigurna ruka", Pib = "100000033", ProcenatPokrica = 50m, Status = U }
        );

        mb.Entity<Valuta>().HasData(
            new { ID = 1L, Kod = "RSD", Naziv = "Srpski dinar", Simbol = "din.", Status = A },
            new { ID = 2L, Kod = "EUR", Naziv = "Evro", Simbol = "€", Status = A },
            new { ID = 3L, Kod = "USD", Naziv = "Američki dolar", Simbol = "$", Status = A },
            new { ID = 4L, Kod = "CHF", Naziv = "Švajcarski franak", Simbol = "Fr.", Status = A },
            new { ID = 5L, Kod = "GBP", Naziv = "Britanska funta", Simbol = "£", Status = U }
        );
    }
}
