namespace KlinikaA1.Domain.Sifarnici;

/// <summary>
/// Zajednička osnova svih šifarnika: CRU + promena stanja, bez brisanja.
/// Prelazi: UObradi → Aktivan, Aktivan ⇄ Pasivan.
/// </summary>
public abstract class Sifarnik
{
    public long ID { get; set; }
    public StatusSifarnika Status { get; private set; } = StatusSifarnika.UObradi;

    public bool JeAktivan => Status == StatusSifarnika.Aktivan;

    public void Aktiviraj()
    {
        if (Status == StatusSifarnika.Aktivan)
            throw new DomainException($"{NazivZaPoruke}: objekat je već u statusu Aktivan.");
        ProveriSpremnostZaAktivaciju();
        Status = StatusSifarnika.Aktivan;
    }

    public void Pasiviraj()
    {
        if (Status != StatusSifarnika.Aktivan)
            throw new DomainException($"{NazivZaPoruke}: samo aktivan objekat može biti pasiviziran (trenutni status: {Status}).");
        Status = StatusSifarnika.Pasivan;
    }

    /// <summary>Podrazumevano nema dodatnih uslova; npr. cenovnik zahteva bar jednu stavku.</summary>
    protected virtual void ProveriSpremnostZaAktivaciju() { }

    /// <summary>Čitljiv naziv objekta za poruke o greškama.</summary>
    protected abstract string NazivZaPoruke { get; }
}
