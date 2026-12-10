using KlinikaA1.DataAccess;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace KlinikaA1.Api.Pozadinski;

/// <summary>
/// Transakcioni outbox → Redis Stream za A2.
/// Događaji su upisani u tabelu Outbox u ISTOJ transakciji kao i promena zakazivanja;
/// ovaj proces ih periodično čita redom i objavljuje (XADD), pa obeležava kao objavljene.
///
/// Garancija je „bar jednom“: ako proces padne posle XADD, a pre upisa ObjavljenoU, događaj se objavi ponovo.
/// Zato svaki događaj nosi svoj ID, a A2 preskače ID koji je već obradio (idempotentnost).
/// </summary>
public class OutboxPublisher(
    IConnectionMultiplexer redis,
    IServiceScopeFactory scopes,
    TimeProvider sat,
    ILogger<OutboxPublisher> log) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private const int VelicinaSerije = 50;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var objavljeno = await ObjaviSeriju(ct);
                if (objavljeno < VelicinaSerije) await Task.Delay(Interval, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Objavljivanje događaja nije uspelo – ponovo za 5s.");
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }

    private async Task<int> ObjaviSeriju(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Context>();

        var dogadjaji = await db.Outbox
            .Where(d => d.ObjavljenoU == null)
            .OrderBy(d => d.NastaloU)
            .Take(VelicinaSerije)
            .ToListAsync(ct);

        var redisDb = redis.GetDatabase();
        foreach (var d in dogadjaji)
        {
            await redisDb.StreamAddAsync(RedisTokovi.Dogadjaji,
            [
                new NameValueEntry("id", d.ID.ToString()),
                new NameValueEntry("tip", d.Tip.ToString()),
                new NameValueEntry("zakazivanjeId", d.ZakazivanjeID),
                new NameValueEntry("nastaloU", d.NastaloU.ToString("O")),
                new NameValueEntry("payload", d.Payload)
            ]);
            d.ObjavljenoU = sat.GetUtcNow().UtcDateTime;
            // Čuvamo posle svakog – ako sledeći XADD pukne, prethodni neće biti objavljeni dvaput
            await db.SaveChangesAsync(ct);
            log.LogInformation("Objavljen događaj {Tip} za zakazivanje {Id}.", d.Tip, d.ZakazivanjeID);
        }
        return dogadjaji.Count;
    }
}
