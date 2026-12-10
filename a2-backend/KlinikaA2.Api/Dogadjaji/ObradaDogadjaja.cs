using System.Text.Json;
using KlinikaA2.Api.Podaci;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA2.Api.Dogadjaji;

/// <summary>Događaj kako ga objavljuje A1 (polja stream poruke + JSON payload).</summary>
public record Dogadjaj(Guid Id, string Tip, long ZakazivanjeId, DateTime NastaloU, Payload Podaci);

/// <summary>Payload iz A1 outbox-a (OutboxFabrika).</summary>
public record Payload(
    string KodRezervacije, string Status, DateOnly DatumZakazivanja, DateTime? PrviTermin,
    int BrojUsluga, decimal UkupnoRsd, bool SaOsiguranjem);

/// <summary>
/// Primenjuje jedan događaj na read model. Idempotentno:
///  1) događaj sa već viđenim ID-om se preskače (duplikat iz „bar jednom“ isporuke);
///  2) događaj stariji od poslednjeg primenjenog ne menja podatke (stigao je van redosleda).
/// </summary>
public class ObradaDogadjaja(A2Context db, TimeProvider sat, ILogger<ObradaDogadjaja> log)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static readonly TimeZoneInfo ZonaKlinike = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    /// <returns>true ako je događaj promenio podatke (treba osvežiti izveštaj).</returns>
    public async Task<bool> Primeni(Dogadjaj d, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (await db.ObradjeniDogadjaji.AnyAsync(x => x.Id == d.Id, ct))
        {
            log.LogInformation("Događaj {Id} je već obrađen – duplikat, preskačem.", d.Id);
            return false;
        }

        var z = await db.Zakazivanja.FindAsync([d.ZakazivanjeId], ct);
        var promenjeno = false;

        if (z is null)
        {
            z = new ZakazivanjeIzvestaj { ZakazivanjeId = d.ZakazivanjeId };
            db.Zakazivanja.Add(z);
            Prepisi(z, d);
            promenjeno = true;
        }
        else if (d.NastaloU >= z.PoslednjiDogadjajU)
        {
            Prepisi(z, d);
            promenjeno = true;
        }
        else
        {
            log.LogWarning("Događaj {Id} ({Tip}) je stariji od poslednjeg primenjenog – podaci se ne menjaju.", d.Id, d.Tip);
        }

        if (promenjeno && d.Tip == "ZakazivanjeIzmenjeno") z.BrojIzmena++;

        db.ObradjeniDogadjaji.Add(new ObradjeniDogadjaj { Id = d.Id, Tip = d.Tip, ObradjenU = sat.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        log.LogInformation("Primenjen {Tip} za zakazivanje {Kod}.", d.Tip, d.Podaci.KodRezervacije);
        return promenjeno;
    }

    private static void Prepisi(ZakazivanjeIzvestaj z, Dogadjaj d)
    {
        var p = d.Podaci;
        z.KodRezervacije = p.KodRezervacije;
        z.Status = p.Status;
        z.DatumZakazivanja = p.DatumZakazivanja;
        z.DatumPrvogTermina = p.PrviTermin is { } t ? DateOnly.FromDateTime(t) : null;
        z.BrojUsluga = p.BrojUsluga;
        z.UkupnoRsd = p.UkupnoRsd;
        z.SaOsiguranjem = p.SaOsiguranjem;
        if (d.Tip == "ZakazivanjeOtkazano")
            z.DatumOtkazivanja = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(d.NastaloU, ZonaKlinike));
        z.PoslednjiDogadjajU = d.NastaloU;
    }
}
