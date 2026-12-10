namespace KlinikaA1.Services.Interfaces.Kes;

/// <summary>Keš (Redis). Obrazac cache-aside: pročitaj iz keša, a ako nema – iz baze, pa upiši u keš.</summary>
public interface ICacheService
{
    Task<T?> Procitaj<T>(string kljuc);
    Task Upisi<T>(string kljuc, T vrednost, TimeSpan? trajanje = null);
    Task Obrisi(string kljuc);
    /// <summary>Briše sve ključeve koji počinju datim prefiksom (npr. „sifarnik:lekari:“).</summary>
    Task ObrisiPoPrefiksu(string prefiks);

    /// <summary>Cache-aside u jednom pozivu.</summary>
    async Task<T> ProcitajIliUcitaj<T>(string kljuc, Func<Task<T>> ucitaj, TimeSpan? trajanje = null)
    {
        var izKesa = await Procitaj<T>(kljuc);
        if (izKesa is not null) return izKesa;
        var vrednost = await ucitaj();
        await Upisi(kljuc, vrednost, trajanje);
        return vrednost;
    }
}

/// <summary>Jedno mesto za sve ključeve keša – da se upis i poništavanje ne bi razišli.</summary>
public static class KljuceviKesa
{
    public const string PrefiksSifarnika = "sifarnik:";
    public static string AktivniSifarnik(string sifarnik) => $"{PrefiksSifarnika}{sifarnik}:aktivni";
    public static string Sifarnik(string sifarnik) => $"{PrefiksSifarnika}{sifarnik}:";
    public const string Termini = "termini:";
}
