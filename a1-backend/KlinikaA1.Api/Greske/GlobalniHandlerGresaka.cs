using KlinikaA1.Domain;
using KlinikaA1.Services.Interfaces;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA1.Api.Greske;

/// <summary>
/// Prevodi izuzetke u HTTP odgovore (RFC 9457 ProblemDetails), da kontroleri ne bi imali try/catch.
///   NijePronadjenoException       → 404
///   DomainException               → 422 (poslovno pravilo ili nedozvoljen prelaz stanja)
///   DbUpdateConcurrencyException  → 409 (neko je u međuvremenu izmenio isti objekat)
///   sve ostalo                    → 500 (bez detalja, detalji idu u log)
/// </summary>
public class GlobalniHandlerGresaka(IProblemDetailsService problemDetails, ILogger<GlobalniHandlerGresaka> log)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (status, naslov, detalj) = ex switch
        {
            NijePronadjenoException => (StatusCodes.Status404NotFound, "Nije pronađeno", ex.Message),
            DomainException => (StatusCodes.Status422UnprocessableEntity, "Poslovno pravilo nije ispunjeno", ex.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Konflikt izmena",
                "Objekat je u međuvremenu izmenjen. Osvežite podatke i pokušajte ponovo."),
            SpoljniServisNedostupanException => (StatusCodes.Status503ServiceUnavailable, "Spoljni servis nedostupan",
                ex.Message + " Pokušajte ponovo za nekoliko minuta."),
            _ => (StatusCodes.Status500InternalServerError, "Greška na serveru", "Došlo je do neočekivane greške.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            log.LogError(ex, "Neobrađena greška za {Putanja}", http.Request.Path);

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = ex,
            ProblemDetails = new ProblemDetails { Status = status, Title = naslov, Detail = detalj }
        });
    }
}
