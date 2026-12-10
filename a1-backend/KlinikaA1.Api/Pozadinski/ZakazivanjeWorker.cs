using System.Text.Json;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using StackExchange.Redis;

namespace KlinikaA1.Api.Pozadinski;

/// <summary>
/// Worker (varijanta C): pretplaćen na Redis Stream sa zahtevima za zakazivanje, preko consumer grupe.
///
/// Zašto Stream + consumer grupa, a ne Pub/Sub kao u primeru:
///  - poruka ostaje u stream-u i kad worker ne radi → ništa se ne gubi;
///  - XREADGROUP daje poruku jednom potrošaču; ona je „pending“ dok je on ne potvrdi sa XACK;
///  - ako worker padne usred obrade, po restartu prvo ponovo obradi svoje pending poruke („0“),
///    pa tek onda čita nove („>“). Obrada je idempotentna (proverava kod rezervacije), pa duplikat ne smeta.
///
/// Poison message: poruka koja je neispravna ili pada {MaxPokusaja} puta zaredom premešta se u dead-letter
/// stream i potvrđuje – inače bi zauvek blokirala sve poruke iza sebe.
///
/// Poruke se obrađuju jedna po jedna – to je i zaštita od dva zahteva za isti termin u istom trenutku.
/// </summary>
public class ZakazivanjeWorker(
    IConnectionMultiplexer redis,
    IServiceScopeFactory scopes,
    ILogger<ZakazivanjeWorker> log) : BackgroundService
{
    private const string ImePotrosaca = "worker-1";
    private const int MaxPokusaja = 5;
    private static readonly TimeSpan PauzaKadNemaPoruka = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan PauzaPosleGreske = TimeSpan.FromSeconds(5);

    /// <summary>Broj neuspelih pokušaja po ID-u poruke (u memoriji – posle restarta kreće od nule, što je u redu).</summary>
    private readonly Dictionary<string, int> _neuspesi = new();

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var db = redis.GetDatabase();
        await NapraviGrupu(db);
        log.LogInformation("Worker pokrenut, čita stream {Stream}.", RedisTokovi.ZahteviZaZakazivanje);

        // Prvo „0“ = moje nepotvrđene poruke (oporavak posle pada), zatim „>“ = nove poruke
        var pozicija = "0";
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var poruke = await db.StreamReadGroupAsync(RedisTokovi.ZahteviZaZakazivanje,
                    RedisTokovi.GrupaWorker, ImePotrosaca, pozicija, count: 10);

                if (poruke.Length == 0)
                {
                    if (pozicija == "0") { pozicija = ">"; continue; } // pending su obrađene
                    await Task.Delay(PauzaKadNemaPoruka, ct);
                    continue;
                }

                var svePotvrdjene = true;
                foreach (var poruka in poruke)
                    svePotvrdjene &= await ObradiJednu(db, poruka, ct);

                if (!svePotvrdjene)
                {
                    // Neka poruka je ostala pending – vrati se na „0“ i pokušaj ponovo posle pauze
                    pozicija = "0";
                    await Task.Delay(PauzaPosleGreske, ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Npr. Redis nedostupan
                log.LogError(ex, "Greška pri čitanju stream-a – pokušavam ponovo za {Pauza}s.", PauzaPosleGreske.TotalSeconds);
                pozicija = "0";
                await Task.Delay(PauzaPosleGreske, ct);
            }
        }
    }

    /// <returns>true ako je poruka potvrđena (obrađena ili premeštena u dead-letter).</returns>
    private async Task<bool> ObradiJednu(IDatabase db, StreamEntry unos, CancellationToken ct)
    {
        var id = unos.Id.ToString();
        ZahtevZaZakazivanjePoruka? poruka;
        try
        {
            poruka = JsonSerializer.Deserialize<ZahtevZaZakazivanjePoruka>(unos["poruka"].ToString(), RedisTokovi.Json);
        }
        catch (JsonException ex)
        {
            await UDeadLetter(db, unos, $"Neispravan JSON: {ex.Message}");
            return true;
        }

        if (poruka?.Zahtev?.Pacijent is null || poruka.Zahtev.Stavke is null || string.IsNullOrEmpty(poruka.KodRezervacije))
        {
            await UDeadLetter(db, unos, "Poruka nema obavezne delove (kod, pacijent, stavke).");
            return true;
        }

        try
        {
            // Novi scope po poruci = novi DbContext (DbContext nije namenjen dugom životu)
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IObradaZahtevaServis>().Obradi(poruka, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var pokusaj = _neuspesi[id] = _neuspesi.GetValueOrDefault(id) + 1;
            if (pokusaj >= MaxPokusaja)
            {
                await UDeadLetter(db, unos, $"Neuspešno posle {pokusaj} pokušaja: {ex.Message}");
                return true;
            }
            // Npr. baza ili kurs-servis nedostupni: bez XACK poruka ostaje pending i biće ponovo obrađena
            log.LogWarning(ex, "Obrada poruke {Id} ({Kod}) nije uspela, pokušaj {Pokusaj}/{Max}.",
                id, poruka.KodRezervacije, pokusaj, MaxPokusaja);
            return false;
        }

        _neuspesi.Remove(id);
        await db.StreamAcknowledgeAsync(RedisTokovi.ZahteviZaZakazivanje, RedisTokovi.GrupaWorker, unos.Id);
        return true;
    }

    private async Task UDeadLetter(IDatabase db, StreamEntry unos, string razlog)
    {
        log.LogError("Poruka {Id} premeštena u dead-letter: {Razlog}", unos.Id, razlog);
        await db.StreamAddAsync(RedisTokovi.ZahteviNeobradivi,
        [
            new NameValueEntry("originalniId", unos.Id),
            new NameValueEntry("razlog", razlog),
            new NameValueEntry("poruka", unos["poruka"])
        ]);
        await db.StreamAcknowledgeAsync(RedisTokovi.ZahteviZaZakazivanje, RedisTokovi.GrupaWorker, unos.Id);
        _neuspesi.Remove(unos.Id.ToString());
    }

    private async Task NapraviGrupu(IDatabase db)
    {
        try
        {
            // MKSTREAM: napravi i stream ako još ne postoji; "0" = grupa čita od početka stream-a
            await db.StreamCreateConsumerGroupAsync(RedisTokovi.ZahteviZaZakazivanje, RedisTokovi.GrupaWorker,
                "0", createStream: true);
        }
        catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))
        {
            // Grupa već postoji – normalno posle prvog pokretanja
        }
    }
}
