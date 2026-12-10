using System.Text.Json;
using System.Text.Json.Serialization;
using KlinikaA1.Services.Interfaces.Kes;
using StackExchange.Redis;

namespace KlinikaA1.Services.Kes;

public class RedisCacheService(IConnectionMultiplexer redis) : ICacheService
{
    /// <summary>Podrazumevano trajanje – zaštitna mreža ako poništavanje nekad promaši.</summary>
    private static readonly TimeSpan PodrazumevanoTrajanje = TimeSpan.FromHours(1);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private IDatabase Db => redis.GetDatabase();

    public async Task<T?> Procitaj<T>(string kljuc)
    {
        var vrednost = await Db.StringGetAsync(kljuc);
        return vrednost.IsNull ? default : JsonSerializer.Deserialize<T>(vrednost.ToString(), Json);
    }

    public Task Upisi<T>(string kljuc, T vrednost, TimeSpan? trajanje = null) =>
        Db.StringSetAsync(kljuc, JsonSerializer.Serialize(vrednost, Json), trajanje ?? PodrazumevanoTrajanje);

    public Task Obrisi(string kljuc) => Db.KeyDeleteAsync(kljuc);

    public async Task ObrisiPoPrefiksu(string prefiks)
    {
        // SCAN (ne KEYS) – ne blokira Redis dok prolazi kroz ključeve
        foreach (var endpoint in redis.GetEndPoints())
        {
            var server = redis.GetServer(endpoint);
            await foreach (var kljuc in server.KeysAsync(pattern: prefiks + "*"))
                await Db.KeyDeleteAsync(kljuc);
        }
    }
}
