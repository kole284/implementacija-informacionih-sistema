using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace KlinikaA1.Api.Controllers;

/// <summary>Nalog administratora iz konfiguracije (sekcija "Admin"). Lozinka se čuva samo kao heš.</summary>
public class AdminNalog
{
    public const string Uloga = "Admin";
    public string KorisnickoIme { get; set; } = "";
    public string LozinkaHes { get; set; } = "";
}

public record PrijavaZahtev(string KorisnickoIme, string Lozinka);
public record KorisnikDto(string KorisnickoIme, string Uloga);

/// <summary>
/// Autentifikacija osoblja: prijava izdaje HttpOnly kolačić sa ulogom Admin,
/// a šifarnici traže tu ulogu ([Authorize(Roles = "Admin")] na SifarnikController).
/// Pacijenti nemaju nalog – njima kod rezervacije + email služe kao pristup.
/// </summary>
[ApiController]
[Route("api/prijava")]
public class PrijavaController(IOptions<AdminNalog> nalog, IPasswordHasher<AdminNalog> hasher) : ControllerBase
{
    /// <summary>Prijava. Pogrešno ime i pogrešna lozinka daju istu poruku, da se ne otkrije koje ime postoji.</summary>
    [HttpPost]
    [EnableRateLimiting("prijava")]
    [ProducesResponseType<KorisnikDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<KorisnikDto>> Prijavi(PrijavaZahtev zahtev)
    {
        var admin = nalog.Value;
        // Heš se proverava uvek (i kad ime ne valja), pa vreme odgovora ne otkriva da li ime postoji
        // Bez podešenog heša (npr. produkcija bez konfiguracije) prijava je zatvorena, ne otvorena
        var lozinkaOk = admin.LozinkaHes.Length > 0 &&
                        hasher.VerifyHashedPassword(admin, admin.LozinkaHes, zahtev.Lozinka ?? "")
                        != PasswordVerificationResult.Failed;
        var imeOk = string.Equals(zahtev.KorisnickoIme?.Trim(), admin.KorisnickoIme, StringComparison.OrdinalIgnoreCase);

        if (!(imeOk && lozinkaOk))
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Prijava nije uspela",
                detail: "Korisničko ime ili lozinka nisu ispravni.");

        var identitet = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, admin.KorisnickoIme), new Claim(ClaimTypes.Role, AdminNalog.Uloga)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identitet));
        return new KorisnikDto(admin.KorisnickoIme, AdminNalog.Uloga);
    }

    /// <summary>Ko je prijavljen – frontend ovim proverava sesiju pre ulaska u administraciju.</summary>
    [HttpGet]
    [Authorize]
    public KorisnikDto Ja() => new(User.Identity!.Name!, AdminNalog.Uloga);

    [HttpDelete]
    public async Task<IActionResult> Odjavi()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}
