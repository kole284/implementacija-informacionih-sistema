using FluentValidation;
using KlinikaA1.Domain;
using KlinikaA1.Services.Interfaces.Sifarnici;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using Microsoft.AspNetCore.Mvc;

namespace KlinikaA1.Api.Controllers;

/// <summary>Search – ponuda za korisnike (samo aktivni objekti i slobodni termini).</summary>
[ApiController]
[Route("api/ponuda")]
public class PonudaController(IZakazivanjeServis servis) : ControllerBase
{
    /// <summary>Usluge koje se mogu uključiti u custom paket, sa cenom iz važećeg cenovnika.</summary>
    [HttpGet("usluge")]
    public Task<List<PonudaUslugeDto>> Usluge() => servis.PonudaUsluga();

    /// <summary>Slobodni termini za uslugu na dan, po lekarima.</summary>
    [HttpGet("termini")]
    public Task<List<SlobodniTerminiLekaraDto>> Termini([FromQuery] long uslugaId, [FromQuery] DateOnly datum) =>
        servis.SlobodniTermini(uslugaId, datum);

    /// <summary>Aktivne osiguravajuće kuće – za izbor osiguranja u čarobnjaku (šifarnik sam je samo za admina).</summary>
    [HttpGet("osiguranja")]
    public Task<List<OsiguravajucaKucaDto>> Osiguranja([FromServices] IOsiguravajucaKucaServis s) =>
        s.VratiSve(StatusSifarnika.Aktivan);

    /// <summary>Aktivne valute plaćanja.</summary>
    [HttpGet("valute")]
    public Task<List<ValutaDto>> Valute([FromServices] IValutaServis s) => s.VratiSve(StatusSifarnika.Aktivan);
}

/// <summary>Zakazivanje custom paketa: Create (asinhrono), Read, Update, Cancel – pristup kodom + email-om.</summary>
[ApiController]
[Route("api/zakazivanja")]
public class ZakazivanjaController(IZakazivanjeServis servis) : ControllerBase
{
    /// <summary>
    /// Create: zahtev se samo proverava po formatu i stavlja na queue.
    /// Vraća 202 Accepted + kod rezervacije; ishod (Aktivno/Odbijeno) se saznaje kroz GET.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<ZahtevPrihvacenDto>(StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ZahtevPrihvacenDto>> Kreiraj(ZakazivanjeZahtev zahtev,
        [FromServices] IValidator<ZakazivanjeZahtev> validator)
    {
        if (await Validiraj(validator, zahtev) is { } greska) return greska;
        var prihvacen = await servis.Prihvati(zahtev);
        return AcceptedAtAction(nameof(Procitaj),
            new { kod = prihvacen.KodRezervacije, email = prihvacen.Email }, prihvacen);
    }

    [HttpGet("{kod}")]
    public Task<ZakazivanjeDto> Procitaj(string kod, [FromQuery] string email) => servis.Procitaj(kod, email);

    [HttpPut("{kod}")]
    public async Task<ActionResult<ZakazivanjeDto>> Izmeni(string kod, IzmenaZahtev zahtev,
        [FromServices] IValidator<IzmenaZahtev> validator)
    {
        if (await Validiraj(validator, zahtev) is { } greska) return greska;
        return await servis.Izmeni(kod, zahtev);
    }

    [HttpPost("{kod}/otkazi")]
    public Task<ZakazivanjeDto> Otkazi(string kod, OtkazivanjeZahtev zahtev) => servis.Otkazi(kod, zahtev);

    private async Task<ActionResult?> Validiraj<T>(IValidator<T> validator, T zahtev)
    {
        var rezultat = await validator.ValidateAsync(zahtev);
        return rezultat.IsValid
            ? null
            : ValidationProblem(new ValidationProblemDetails(rezultat.ToDictionary()) { Title = "Podaci nisu ispravni" });
    }
}
