namespace KlinikaA1.Services.Interfaces;

/// <summary>Traženi objekat ne postoji → HTTP 404.</summary>
public class NijePronadjenoException(string sta, long id) : Exception($"U šifarniku „{sta}“ ne postoji zapis sa ID {id}.");
