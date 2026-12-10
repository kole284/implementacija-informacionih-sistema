using KlinikaA1.Domain;

namespace KlinikaA1.Services.Interfaces.Sifarnici;

/// <summary>
/// Zajednički ugovor svih šifarnika: CRU + promena stanja (nema brisanja).
/// </summary>
/// <typeparam name="TOdgovor">DTO koji se vraća klijentu (i čuva u kešu).</typeparam>
/// <typeparam name="TZahtev">DTO za Create i Update (isti skup polja).</typeparam>
public interface ISifarnikServis<TOdgovor, in TZahtev>
{
    /// <summary>ReadAll. Bez filtera – admin vidi sve; sa statusom Aktivan – ide preko keša.</summary>
    Task<List<TOdgovor>> VratiSve(StatusSifarnika? status = null);
    Task<TOdgovor> VratiPoId(long id);
    Task<TOdgovor> Kreiraj(TZahtev zahtev);
    Task<TOdgovor> Izmeni(long id, TZahtev zahtev);
    Task<TOdgovor> Aktiviraj(long id);
    Task<TOdgovor> Pasiviraj(long id);
}

public interface IUslugaServis : ISifarnikServis<UslugaDto, UslugaZahtev>;
public interface ILekarServis : ISifarnikServis<LekarDto, LekarZahtev>;
public interface IRasporedRadaServis : ISifarnikServis<RasporedRadaDto, RasporedRadaZahtev>;
public interface ICenovnikServis : ISifarnikServis<CenovnikDto, CenovnikZahtev>;
public interface IOsiguravajucaKucaServis : ISifarnikServis<OsiguravajucaKucaDto, OsiguravajucaKucaZahtev>;
public interface IValutaServis : ISifarnikServis<ValutaDto, ValutaZahtev>;
