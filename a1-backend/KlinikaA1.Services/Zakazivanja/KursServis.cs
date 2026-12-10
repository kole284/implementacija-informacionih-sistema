using System.Net.Http.Json;
using System.Text.Json.Serialization;
using KlinikaA1.Domain.Sifarnici;
using KlinikaA1.Services.Interfaces.Kes;
using KlinikaA1.Services.Interfaces.Zakazivanja;

namespace KlinikaA1.Services.Zakazivanja;

/// <summary>
/// Klijent za kurs.resenje.org (podaci NBS). BaseAddress se podešava u Program.cs (appsettings "KursApi").
/// Kurs se menja jednom dnevno, pa se kešira u Redis-u do kraja dana.
/// </summary>
public class KursServis(HttpClient http, ICacheService kes) : IKursServis
{
    public async Task<decimal> SrednjiKurs(string kodValute, CancellationToken ct = default)
    {
        var kod = kodValute.ToUpperInvariant();
        if (kod == Valuta.BaznaValuta) return 1m;

        var danas = DateOnly.FromDateTime(Vreme.ULokalno(DateTime.UtcNow));
        var kljuc = $"kurs:{kod}:{danas:yyyy-MM-dd}";
        var izKesa = await kes.Procitaj<decimal?>(kljuc);
        if (izKesa is not null) return izKesa.Value;

        KursOdgovor? odgovor;
        try
        {
            odgovor = await http.GetFromJsonAsync<KursOdgovor>($"{kod.ToLowerInvariant()}/rates/today", ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new SpoljniServisNedostupanException($"Servis kursne liste nije dostupan ({kod}).", ex);
        }

        if (odgovor is null || odgovor.ExchangeMiddle <= 0)
            throw new SpoljniServisNedostupanException($"Servis kursne liste nije vratio kurs za {kod}.");

        // Parity: kurs je dat za „parity“ jedinica (npr. 100 JPY), svodimo na 1 jedinicu
        var kurs = Math.Round(odgovor.ExchangeMiddle / Math.Max(odgovor.Parity, 1), 6);
        await kes.Upisi(kljuc, kurs, TimeSpan.FromHours(24));
        return kurs;
    }

    private record KursOdgovor(
        [property: JsonPropertyName("exchange_middle")] decimal ExchangeMiddle,
        [property: JsonPropertyName("parity")] int Parity);
}
