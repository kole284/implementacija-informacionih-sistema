using System.Globalization;
using System.Text.Json;
using StackExchange.Redis;

namespace KlinikaA2.Api.Dogadjaji;

/// <summary>
/// Backend A2 je pretplaćen na stream događaja iz A1 (varijanta C) kroz sopstvenu consumer grupu.
/// Svaka grupa ima svoju poziciju u stream-u: A2 čita sve događaje nezavisno od bilo koga drugog,
/// a kad se prvi put pokrene, grupa počinje od početka („0“) – pa se izveštaj popuni i istorijom.
/// </summary>
public class DogadjajiConsumer(
    IConnectionMultiplexer redis,
    IServiceScopeFactory scopes,
    ObavestenjaIzvestaja obavestenja,
    ILogger<DogadjajiConsumer> log) : BackgroundService
{
    public const string Stream = "zakazivanja:dogadjaji";
    private const string Grupa = "a2-izvestaji";
    private const string Potrosac = "a2-1";

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var db = redis.GetDatabase();
        try { await db.StreamCreateConsumerGroupAsync(Stream, Grupa, "0", createStream: true); }
        catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP")) { }

        log.LogInformation("A2 consumer pokrenut, čita {Stream} (grupa {Grupa}).", Stream, Grupa);

        var pozicija = "0"; // prvo nepotvrđeni (oporavak), zatim novi
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var unosi = await db.StreamReadGroupAsync(Stream, Grupa, Potrosac, pozicija, count: 50);
                if (unosi.Length == 0)
                {
                    if (pozicija == "0") { pozicija = ">"; continue; }
                    await Task.Delay(500, ct);
                    continue;
                }

                var bilo = false;
                foreach (var unos in unosi)
                {
                    bilo |= await ObradiJedan(unos, ct);
                    await db.StreamAcknowledgeAsync(Stream, Grupa, unos.Id);
                }

                // Jedno obaveštenje po seriji – klijenti ponovo učitaju izveštaj
                if (bilo) obavestenja.Objavi();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Npr. baza A2 nedostupna – poruka nije potvrđena, biće ponovo pročitana
                log.LogError(ex, "Greška pri obradi događaja – ponovo za 5s.");
                pozicija = "0";
                await Task.Delay(5000, ct);
            }
        }
    }

    private async Task<bool> ObradiJedan(StreamEntry unos, CancellationToken ct)
    {
        Dogadjaj d;
        try
        {
            d = new Dogadjaj(
                Guid.Parse(unos["id"].ToString()),
                unos["tip"].ToString(),
                long.Parse(unos["zakazivanjeId"].ToString()),
                DateTime.Parse(unos["nastaloU"].ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                    .ToUniversalTime(),
                JsonSerializer.Deserialize<Payload>(unos["payload"].ToString(), ObradaDogadjaja.Json)!);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentNullException)
        {
            // Neispravan događaj nikad neće postati ispravan – beleži se i potvrđuje (ne blokira ostale)
            log.LogError(ex, "Neispravan događaj {Id} – preskačem.", unos.Id);
            return false;
        }

        using var scope = scopes.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ObradaDogadjaja>().Primeni(d, ct);
    }
}
