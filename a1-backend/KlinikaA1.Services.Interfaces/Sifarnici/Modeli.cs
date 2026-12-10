using KlinikaA1.Domain;

namespace KlinikaA1.Services.Interfaces.Sifarnici;

// Zahtev = ono što klijent šalje za Create/Update. Dto = ono što API vraća.
// Status se nikad ne šalje u zahtevu – menja se samo kroz /aktiviraj i /pasiviraj.

public record UslugaZahtev(string Naziv, string? Opis, int TrajanjeMin);
public record UslugaDto(long Id, string Naziv, string? Opis, int TrajanjeMin, StatusSifarnika Status);

public record LekarZahtev(string BrojLicence, string Ime, string Prezime, string? Email, string? Telefon, List<long> UslugeIds);
public record UslugaUkratko(long Id, string Naziv);
public record LekarDto(long Id, string BrojLicence, string Ime, string Prezime, string? Email, string? Telefon,
    StatusSifarnika Status, List<UslugaUkratko> Usluge);

public record RasporedRadaZahtev(long LekarId, DateOnly Datum, TimeOnly VremeOd, TimeOnly VremeDo);
public record RasporedRadaDto(long Id, long LekarId, string Lekar, DateOnly Datum, TimeOnly VremeOd, TimeOnly VremeDo,
    StatusSifarnika Status);

public record StavkaCenovnikaZahtev(long UslugaId, decimal CenaRsd);
public record CenovnikZahtev(string Naziv, DateOnly VaziOd, DateOnly? VaziDo, List<StavkaCenovnikaZahtev> Stavke);
public record StavkaCenovnikaDto(long UslugaId, string Usluga, decimal CenaRsd);
public record CenovnikDto(long Id, string Naziv, DateOnly VaziOd, DateOnly? VaziDo, StatusSifarnika Status,
    List<StavkaCenovnikaDto> Stavke);

public record OsiguravajucaKucaZahtev(string Naziv, string Pib, decimal ProcenatPokrica);
public record OsiguravajucaKucaDto(long Id, string Naziv, string Pib, decimal ProcenatPokrica, StatusSifarnika Status);

public record ValutaZahtev(string Kod, string Naziv, string? Simbol);
public record ValutaDto(long Id, string Kod, string Naziv, string? Simbol, StatusSifarnika Status);
