using System.Collections.Concurrent;
using System.Threading.Channels;

namespace KlinikaA2.Api.Dogadjaji;

/// <summary>
/// Obaveštava otvorene SSE konekcije da su se podaci izveštaja promenili.
/// Svaki klijent ima svoj Channel; consumer posle obrade događaja upiše signal u sve.
/// </summary>
public class ObavestenjaIzvestaja
{
    private readonly ConcurrentDictionary<Guid, Channel<DateTime>> _pretplatnici = new();

    public (Guid Id, ChannelReader<DateTime> Citac) Pretplati()
    {
        // Ograničen kanal: ako klijent kasni, stari signali se odbacuju (bitan je samo poslednji)
        var kanal = Channel.CreateBounded<DateTime>(new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
        var id = Guid.NewGuid();
        _pretplatnici[id] = kanal;
        return (id, kanal.Reader);
    }

    public void Odjavi(Guid id) => _pretplatnici.TryRemove(id, out _);

    public void Objavi()
    {
        var sada = DateTime.UtcNow;
        foreach (var kanal in _pretplatnici.Values) kanal.Writer.TryWrite(sada);
    }
}
