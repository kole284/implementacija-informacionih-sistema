namespace KlinikaA1.Domain;

/// <summary>Stanja svakog objekta šifarnika (vidi dijagram prelaza stanja u docs/model-a1.md).</summary>
public enum StatusSifarnika
{
    UObradi,
    Aktivan,
    Pasivan
}

/// <summary>Stanja zakazivanja custom paketa.</summary>
public enum StatusZakazivanja
{
    UObradi,
    Aktivno,
    Odbijeno,
    Otkazano
}

public enum StatusPromoKoda
{
    Vazeci,
    Iskoriscen,
    Nevazeci
}

public enum TipDogadjaja
{
    ZakazivanjeKreirano,
    ZakazivanjeIzmenjeno,
    ZakazivanjeOtkazano
}
