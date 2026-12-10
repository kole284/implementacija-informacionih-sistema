using KlinikaA1.Domain;

namespace KlinikaA1.Services.Interfaces.Zakazivanja;

// ---------------------------------------------------------------- Search (ponuda)

/// <summary>Usluga koja se trenutno nudi: aktivna, ima cenu u važećem cenovniku i bar jednog aktivnog lekara.</summary>
public record PonudaUslugeDto(long Id, string Naziv, string? Opis, int TrajanjeMin, decimal CenaRsd);

/// <summary>Slobodan termin. Vremena su u UTC; frontend ih prikazuje u lokalnom vremenu.</summary>
public record TerminDto(DateTime Pocetak, DateTime Kraj);
public record SlobodniTerminiLekaraDto(long LekarId, string Lekar, List<TerminDto> Termini);

// ---------------------------------------------------------------- Create / Update

public record PacijentZahtev(
    string Ime, string Prezime, string Jmbg, DateOnly DatumRodjenja,
    string Email, string Telefon, string? Adresa);

/// <summary>Jedna stavka custom paketa: usluga, lekar i početak (UTC).</summary>
public record StavkaZahtev(long UslugaId, long LekarId, DateTime Pocetak);

public record ZakazivanjeZahtev(
    PacijentZahtev Pacijent,
    string EmailPotvrda,
    long? OsiguravajucaKucaId,
    string? BrojPolise,
    long ValutaId,
    string? PromoKod,
    List<StavkaZahtev> Stavke);

/// <summary>Odgovor na Create (HTTP 202): zahtev je na queue-u, ishod se saznaje kroz Read.</summary>
public record ZahtevPrihvacenDto(string KodRezervacije, string Email, StatusZakazivanja Status);

public record IzmenaZahtev(string Email, List<StavkaZahtev> Stavke);
public record OtkazivanjeZahtev(string Email);

// ---------------------------------------------------------------- Read

public record StavkaDto(int Rb, long UslugaId, string Usluga, long LekarId, string Lekar,
    DateTime Pocetak, DateTime Kraj, decimal CenaRsd);

public record ObracunDto(decimal OsnovicaRsd, decimal PopustOsiguranjeRsd, decimal PopustPromoRsd,
    decimal UkupnoRsd, string Valuta, decimal Kurs, decimal UkupnoValuta);

public record PromoKodDto(string Kod, decimal ProcenatPopusta, StatusPromoKoda Status, DateTime VaziDo);

public record ZakazivanjeDto(
    string KodRezervacije,
    StatusZakazivanja Status,
    string? RazlogOdbijanja,
    PacijentZahtev? Pacijent,
    string? OsiguravajucaKuca,
    string? BrojPolise,
    ObracunDto? Obracun,
    PromoKodDto? GenerisaniPromoKod,
    string? IskorisceniPromoKod,
    List<StavkaDto> Stavke,
    DateTime? KreiranoU,
    DateTime? IzmenjenoU,
    DateTime? OtkazanoU,
    /// <summary>Da li su izmena i otkazivanje još dozvoljeni (status + rok).</summary>
    bool MozeSeMenjati,
    /// <summary>Do kada je izmena/otkazivanje moguće.</summary>
    DateTime? RokZaIzmenu);

// ---------------------------------------------------------------- Queue

/// <summary>Poruka na Redis Stream-u – zahtev za kreiranje koji čeka worker.</summary>
public record ZahtevZaZakazivanjePoruka(string KodRezervacije, DateTime PrimljenoU, ZakazivanjeZahtev Zahtev);

/// <summary>Nazivi Redis Stream-ova i grupa (zajednički za API, worker i A2).</summary>
public static class RedisTokovi
{
    /// <summary>Iste JSON opcije za upis i čitanje poruka (camelCase, bez obzira na velika i mala slova).</summary>
    public static readonly System.Text.Json.JsonSerializerOptions Json =
        new(System.Text.Json.JsonSerializerDefaults.Web);

    public const string ZahteviZaZakazivanje = "zakazivanja:zahtevi";
    /// <summary>Dead-letter: poruke koje ne mogu da se obrade (neispravne ili padaju i posle više pokušaja).</summary>
    public const string ZahteviNeobradivi = "zakazivanja:zahtevi:dlq";
    public const string GrupaWorker = "a1-worker";

    public const string Dogadjaji = "zakazivanja:dogadjaji";

    /// <summary>Oznaka da je zahtev primljen, a worker ga još nije obradio (vrednost = email).</summary>
    public static string UObradi(string kod) => $"zakazivanje:uobradi:{kod}";
}
