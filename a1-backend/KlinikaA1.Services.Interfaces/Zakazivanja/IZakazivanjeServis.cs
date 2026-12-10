namespace KlinikaA1.Services.Interfaces.Zakazivanja;

/// <summary>Paket SK „Zakazivanje custom paketa“: Search, Create, Read, Update, Cancel.</summary>
public interface IZakazivanjeServis
{
    // Search
    Task<List<PonudaUslugeDto>> PonudaUsluga();
    Task<List<SlobodniTerminiLekaraDto>> SlobodniTermini(long uslugaId, DateOnly datum);

    // Create – samo prihvata zahtev i stavlja ga na queue (varijanta C)
    Task<ZahtevPrihvacenDto> Prihvati(ZakazivanjeZahtev zahtev);

    // Read – pristup preko koda rezervacije i email adrese
    Task<ZakazivanjeDto> Procitaj(string kod, string email);

    // Update – sinhrono, sa proverom raspoloživosti i ponovnim obračunom
    Task<ZakazivanjeDto> Izmeni(string kod, IzmenaZahtev zahtev);

    // Cancel – logičko otkazivanje
    Task<ZakazivanjeDto> Otkazi(string kod, OtkazivanjeZahtev zahtev);
}

/// <summary>Obrada jednog zahteva sa queue-a (poziva worker).</summary>
public interface IObradaZahtevaServis
{
    Task Obradi(ZahtevZaZakazivanjePoruka poruka, CancellationToken ct);
}

/// <summary>Spoljni web servis – srednji kurs NBS.</summary>
public interface IKursServis
{
    /// <summary>Koliko RSD vredi 1 jedinica valute (za RSD vraća 1).</summary>
    Task<decimal> SrednjiKurs(string kodValute, CancellationToken ct = default);
}

/// <summary>Spoljni servis nije dostupan → worker ponavlja obradu, API vraća 503.</summary>
public class SpoljniServisNedostupanException(string poruka, Exception? uzrok = null) : Exception(poruka, uzrok);
