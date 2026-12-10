namespace KlinikaA1.Domain;

/// <summary>
/// Kršenje poslovnog pravila ili nedozvoljen prelaz stanja.
/// API ga prevodi u HTTP 409/422 sa porukom za korisnika.
/// </summary>
public class DomainException(string poruka) : Exception(poruka);
