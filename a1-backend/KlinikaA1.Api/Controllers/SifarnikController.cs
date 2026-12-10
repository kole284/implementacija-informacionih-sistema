using FluentValidation;
using KlinikaA1.Domain;
using KlinikaA1.Services.Interfaces.Sifarnici;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikaA1.Api.Controllers;

/// <summary>
/// Isti REST ugovor za sve šifarnike:
///   GET    /api/{sifarnik}?status=Aktivan   ReadAll (opciono filtrirano po statusu)
///   GET    /api/{sifarnik}/{id}             Read
///   POST   /api/{sifarnik}                  Create  (novi objekat je UObradi)
///   PUT    /api/{sifarnik}/{id}             Update
///   POST   /api/{sifarnik}/{id}/aktiviraj   UObradi|Pasivan → Aktivan
///   POST   /api/{sifarnik}/{id}/pasiviraj   Aktivan → Pasivan
/// Greške (404, 409, 422) pretvara GlobalniHandlerGresaka u ProblemDetails.
/// Ceo šifarnik (i čitanje i izmene) je samo za prijavljenog administratora: bez kolačića 401.
/// Pacijentu potrebni aktivni podaci idu preko javnog /api/ponuda.
/// </summary>
[ApiController]
[Authorize(Roles = AdminNalog.Uloga)]
public abstract class SifarnikController<TOdgovor, TZahtev>(
    ISifarnikServis<TOdgovor, TZahtev> servis,
    IValidator<TZahtev> validator) : ControllerBase
{
    [HttpGet]
    public Task<List<TOdgovor>> VratiSve([FromQuery] StatusSifarnika? status) => servis.VratiSve(status);

    [HttpGet("{id:long}")]
    public Task<TOdgovor> VratiPoId(long id) => servis.VratiPoId(id);

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TOdgovor>> Kreiraj(TZahtev zahtev)
    {
        if (await Validiraj(zahtev) is { } greska) return greska;
        var kreiran = await servis.Kreiraj(zahtev);
        return CreatedAtAction(nameof(VratiPoId), new { id = IdOd(kreiran) }, kreiran);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<TOdgovor>> Izmeni(long id, TZahtev zahtev)
    {
        if (await Validiraj(zahtev) is { } greska) return greska;
        return await servis.Izmeni(id, zahtev);
    }

    [HttpPost("{id:long}/aktiviraj")]
    public Task<TOdgovor> Aktiviraj(long id) => servis.Aktiviraj(id);

    [HttpPost("{id:long}/pasiviraj")]
    public Task<TOdgovor> Pasiviraj(long id) => servis.Pasiviraj(id);

    private async Task<ActionResult?> Validiraj(TZahtev zahtev)
    {
        var rezultat = await validator.ValidateAsync(zahtev);
        if (rezultat.IsValid) return null;
        // Isti oblik kao automatska ASP.NET validacija: { errors: { polje: [poruke] } }
        return ValidationProblem(new ValidationProblemDetails(rezultat.ToDictionary()) { Title = "Podaci nisu ispravni" });
    }

    // Svi DTO-i imaju Id kao prvo svojstvo (record) – čita se refleksijom samo za Location zaglavlje
    private static object? IdOd(TOdgovor dto) => typeof(TOdgovor).GetProperty("Id")?.GetValue(dto);
}

[Route("api/usluge")]
public class UslugeController(IUslugaServis s, IValidator<UslugaZahtev> v)
    : SifarnikController<UslugaDto, UslugaZahtev>(s, v);

[Route("api/lekari")]
public class LekariController(ILekarServis s, IValidator<LekarZahtev> v)
    : SifarnikController<LekarDto, LekarZahtev>(s, v);

[Route("api/smene")]
public class SmeneController(IRasporedRadaServis s, IValidator<RasporedRadaZahtev> v)
    : SifarnikController<RasporedRadaDto, RasporedRadaZahtev>(s, v);

[Route("api/cenovnici")]
public class CenovniciController(ICenovnikServis s, IValidator<CenovnikZahtev> v)
    : SifarnikController<CenovnikDto, CenovnikZahtev>(s, v);

[Route("api/osiguranja")]
public class OsiguranjaController(IOsiguravajucaKucaServis s, IValidator<OsiguravajucaKucaZahtev> v)
    : SifarnikController<OsiguravajucaKucaDto, OsiguravajucaKucaZahtev>(s, v);

[Route("api/valute")]
public class ValuteController(IValutaServis s, IValidator<ValutaZahtev> v)
    : SifarnikController<ValutaDto, ValutaZahtev>(s, v);
