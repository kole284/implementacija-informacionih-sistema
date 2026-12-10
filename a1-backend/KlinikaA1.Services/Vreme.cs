namespace KlinikaA1.Services;

/// <summary>
/// Baza čuva vreme u UTC (timestamptz), a smene su u lokalnom vremenu klinike (Beograd).
/// Sve konverzije idu kroz ovu klasu, da se zona ne bi „izgubila“ negde usput.
/// </summary>
public static class Vreme
{
    public static readonly TimeZoneInfo ZonaKlinike = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    public static DateTime ULokalno(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), ZonaKlinike);

    public static DateTime UUtc(DateTime lokalno) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(lokalno, DateTimeKind.Unspecified), ZonaKlinike);
}
