using KlinikaA2.Api.Dogadjaji;
using KlinikaA2.Api.Podaci;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA2.Api.Controllers;

public enum Grupisanje
{
    /// <summary>Po danu kada je paket zakazan.</summary>
    DatumZakazivanja,
    /// <summary>Po danu prvog termina (opterećenje klinike).</summary>
    DatumTermina
}

public record DanIzvestaja(DateOnly Datum, int Zakazano, int Aktivno, int Otkazano, decimal PrihodRsd);

public record IzvestajPoDanima(
    Grupisanje Grupisanje, DateOnly Od, DateOnly Do,
    int UkupnoZakazano, int UkupnoAktivno, int UkupnoOtkazano, decimal UkupnoPrihodRsd,
    List<DanIzvestaja> Dani);

[ApiController]
[Route("api/izvestaji")]
public class IzvestajiController(A2Context db) : ControllerBase
{
    /// <summary>
    /// Broj zakazanih custom paketa po danima. Svaki dan u opsegu je u rezultatu (i sa nulom),
    /// da linijski grafikon ne bi „preskakao“ dane.
    /// Prihod = zbir aktivnih (otkazani se ne naplaćuju).
    /// </summary>
    [HttpGet("custom-paketi-po-danima")]
    public async Task<ActionResult<IzvestajPoDanima>> CustomPaketiPoDanima(
        [FromQuery] DateOnly? od, [FromQuery] DateOnly? @do,
        [FromQuery] Grupisanje grupisanje = Grupisanje.DatumZakazivanja)
    {
        var danas = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ObradaDogadjaja.ZonaKlinike));
        // Podrazumevano: poslednje 2 nedelje zakazivanja, odnosno naredne 4 nedelje termina
        var pocetak = od ?? (grupisanje == Grupisanje.DatumZakazivanja ? danas.AddDays(-13) : danas);
        var kraj = @do ?? (grupisanje == Grupisanje.DatumZakazivanja ? danas : danas.AddDays(27));
        if (kraj < pocetak) return Problem("Datum „do“ je pre datuma „od“.", statusCode: 400);
        if (kraj.DayNumber - pocetak.DayNumber > 366) return Problem("Opseg može biti najviše godinu dana.", statusCode: 400);

        var upit = db.Zakazivanja.AsNoTracking();
        var poDanu = grupisanje == Grupisanje.DatumZakazivanja
            ? await upit.Where(z => z.DatumZakazivanja >= pocetak && z.DatumZakazivanja <= kraj)
                .GroupBy(z => z.DatumZakazivanja)
                .Select(g => new DanIzvestaja(g.Key, g.Count(),
                    g.Count(z => z.Status == "Aktivno"), g.Count(z => z.Status == "Otkazano"),
                    g.Where(z => z.Status == "Aktivno").Sum(z => z.UkupnoRsd)))
                .ToDictionaryAsync(x => x.Datum)
            : await upit.Where(z => z.DatumPrvogTermina >= pocetak && z.DatumPrvogTermina <= kraj)
                .GroupBy(z => z.DatumPrvogTermina!.Value)
                .Select(g => new DanIzvestaja(g.Key, g.Count(),
                    g.Count(z => z.Status == "Aktivno"), g.Count(z => z.Status == "Otkazano"),
                    g.Where(z => z.Status == "Aktivno").Sum(z => z.UkupnoRsd)))
                .ToDictionaryAsync(x => x.Datum);

        var dani = Enumerable.Range(0, kraj.DayNumber - pocetak.DayNumber + 1)
            .Select(i => pocetak.AddDays(i))
            .Select(d => poDanu.GetValueOrDefault(d) ?? new DanIzvestaja(d, 0, 0, 0, 0))
            .ToList();

        return new IzvestajPoDanima(grupisanje, pocetak, kraj,
            dani.Sum(d => d.Zakazano), dani.Sum(d => d.Aktivno), dani.Sum(d => d.Otkazano), dani.Sum(d => d.PrihodRsd),
            dani);
    }
}
