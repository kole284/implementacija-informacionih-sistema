using KlinikaA1.Domain;
using KlinikaA1.Domain.Sifarnici;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA1.DataAccess;

/// <summary>
/// Podaci koji zavise od današnjeg datuma, pa ne mogu u migraciju.
/// Poziva se pri pokretanju API-ja u Development okruženju; idempotentno je (dodaje samo smene koje fale).
/// </summary>
public static class RazvojniPodaci
{
    private static readonly (TimeOnly Od, TimeOnly Do)[] Smene =
    [
        (new TimeOnly(8, 0), new TimeOnly(14, 0)),   // prepodne
        (new TimeOnly(14, 0), new TimeOnly(20, 0)),  // popodne
    ];

    /// <summary>Za svakog aktivnog lekara pravi smene radnim danima narednih <paramref name="dana"/> dana.</summary>
    public static async Task PopuniRasporedAsync(Context db, int dana = 60, CancellationToken ct = default)
    {
        var danas = DateOnly.FromDateTime(DateTime.Today);
        var lekari = await db.Lekari.Where(l => l.Status == StatusSifarnika.Aktivan).ToListAsync(ct);
        var postojece = (await db.RasporediRada
                .Where(r => r.Datum >= danas)
                .Select(r => new { r.LekarID, r.Datum })
                .ToListAsync(ct))
            .ToHashSet();

        for (var d = 0; d < dana; d++)
        {
            var datum = danas.AddDays(d);
            if (datum.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

            foreach (var lekar in lekari)
            {
                if (postojece.Contains(new { LekarID = lekar.ID, Datum = datum })) continue;

                // Lekari se smenjuju: parni ID prepodne parnim danima, popodne neparnim, i obrnuto
                var (od, @do) = Smene[(int)((lekar.ID + datum.DayNumber) % 2)];
                var smena = new RasporedRada { LekarID = lekar.ID, Datum = datum, VremeOd = od, VremeDo = @do };
                smena.Aktiviraj();
                db.RasporediRada.Add(smena);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
