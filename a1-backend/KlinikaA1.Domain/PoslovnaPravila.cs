namespace KlinikaA1.Domain;

/// <summary>Konstante poslovnih pravila (sekcija 3 u docs/model-a1.md).</summary>
public static class PoslovnaPravila
{
    public const int MinStavkiUPaketu = 2;
    public const int MaxStavkiUPaketu = 6;

    /// <summary>Prva stavka paketa najranije ovoliko sati od trenutka zakazivanja.</summary>
    public const int MinSatiUnapred = 24;

    /// <summary>Prva stavka paketa najkasnije ovoliko dana od trenutka zakazivanja.</summary>
    public const int MaxDanaUnapred = 60;

    /// <summary>Izmena i otkazivanje dozvoljeni najkasnije ovoliko sati pre prve stavke.</summary>
    public const int RokIzmeneSati = 24;

    /// <summary>Minimalni razmak između dve stavke istog paketa (pacijent prelazi iz ordinacije u ordinaciju).</summary>
    public const int MinRazmakIzmedjuStavkiMin = 15;

    public const decimal PromoKodProcenatPopusta = 10m;
    public const int PromoKodVaziDana = 90;
}
