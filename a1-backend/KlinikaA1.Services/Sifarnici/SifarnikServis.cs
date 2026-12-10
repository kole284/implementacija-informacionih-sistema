using KlinikaA1.DataAccess;
using KlinikaA1.Domain;
using KlinikaA1.Domain.Sifarnici;
using KlinikaA1.Services.Interfaces;
using KlinikaA1.Services.Interfaces.Kes;
using KlinikaA1.Services.Interfaces.Sifarnici;
using Microsoft.EntityFrameworkCore;

namespace KlinikaA1.Services.Sifarnici;

/// <summary>
/// Zajednička logika svih šifarnika: ReadAll (sa kešom za aktivne), Read, promena stanja i poništavanje keša.
/// Izvedena klasa piše samo ono što je specifično: mapiranje, Create/Update i dodatne provere.
/// </summary>
public abstract class SifarnikServis<TEntitet, TOdgovor, TZahtev>(Context db, ICacheService kes)
    : ISifarnikServis<TOdgovor, TZahtev>
    where TEntitet : Sifarnik
{
    protected Context Db { get; } = db;

    /// <summary>Ime šifarnika u ključu keša i porukama, npr. „usluge“.</summary>
    protected abstract string Naziv { get; }

    /// <summary>Upit sa potrebnim Include-ovima i redosledom.</summary>
    protected virtual IQueryable<TEntitet> Upit => Db.Set<TEntitet>().OrderBy(x => x.ID);

    protected abstract TOdgovor Mapiraj(TEntitet entitet);
    protected abstract Task Popuni(TEntitet entitet, TZahtev zahtev);

    /// <summary>Dodatne provere koje traže bazu (npr. preklapanje cenovnika). Domenske provere su u Aktiviraj().</summary>
    protected virtual Task PreAktivacije(TEntitet entitet) => Task.CompletedTask;
    protected virtual Task PrePasivizacije(TEntitet entitet) => Task.CompletedTask;

    /// <summary>Ključevi drugih šifarnika koji sadrže podatke ovog (npr. lekar u DTO-u sadrži nazive usluga).</summary>
    protected virtual IEnumerable<string> ZavisniSifarnici => [];

    public async Task<List<TOdgovor>> VratiSve(StatusSifarnika? status = null)
    {
        if (status == StatusSifarnika.Aktivan)
        {
            // Aktivni se čitaju najčešće (padajući meniji u SK) → keš
            return await kes.ProcitajIliUcitaj(KljuceviKesa.AktivniSifarnik(Naziv), () => Ucitaj(status));
        }
        return await Ucitaj(status);
    }

    private async Task<List<TOdgovor>> Ucitaj(StatusSifarnika? status)
    {
        var upit = Upit.AsNoTracking();
        if (status is not null) upit = upit.Where(x => x.Status == status);
        return (await upit.ToListAsync()).Select(Mapiraj).ToList();
    }

    public async Task<TOdgovor> VratiPoId(long id) => Mapiraj(await Nadji(id, pracenje: false));

    public async Task<TOdgovor> Kreiraj(TZahtev zahtev)
    {
        var entitet = NoviEntitet();
        await Popuni(entitet, zahtev);
        Db.Set<TEntitet>().Add(entitet);
        return await Sacuvaj(entitet);
    }

    public async Task<TOdgovor> Izmeni(long id, TZahtev zahtev)
    {
        var entitet = await Nadji(id);
        await Popuni(entitet, zahtev);
        return await Sacuvaj(entitet);
    }

    public async Task<TOdgovor> Aktiviraj(long id)
    {
        var entitet = await Nadji(id);
        await PreAktivacije(entitet);
        entitet.Aktiviraj();
        return await Sacuvaj(entitet);
    }

    public async Task<TOdgovor> Pasiviraj(long id)
    {
        var entitet = await Nadji(id);
        await PrePasivizacije(entitet);
        entitet.Pasiviraj();
        return await Sacuvaj(entitet);
    }

    protected virtual TEntitet NoviEntitet() => Activator.CreateInstance<TEntitet>();

    protected async Task<TEntitet> Nadji(long id, bool pracenje = true)
    {
        var upit = pracenje ? Upit : Upit.AsNoTracking();
        return await upit.FirstOrDefaultAsync(x => x.ID == id)
               ?? throw new NijePronadjenoException(Naziv, id);
    }

    private async Task<TOdgovor> Sacuvaj(TEntitet entitet)
    {
        await Db.SaveChangesAsync();
        // Poništi keš tek POSLE uspešnog upisa u bazu
        await kes.ObrisiPoPrefiksu(KljuceviKesa.Sifarnik(Naziv));
        foreach (var zavisni in ZavisniSifarnici)
            await kes.ObrisiPoPrefiksu(KljuceviKesa.Sifarnik(zavisni));
        // Slobodni termini zavise od usluga, lekara i smena – najjednostavnije je uvek ih poništiti
        await kes.ObrisiPoPrefiksu(KljuceviKesa.Termini);
        // Ponovo učitaj sa Include-ovima da bi DTO imao sve (npr. nazive usluga)
        return await VratiPoId(entitet.ID);
    }

    /// <summary>Pomoćna provera jedinstvenosti (lepša poruka od greške unique indeksa).</summary>
    protected async Task ZahtevajJedinstveno(IQueryable<TEntitet> isti, long trenutniId, string poruka)
    {
        if (await isti.AnyAsync(x => x.ID != trenutniId))
            throw new DomainException(poruka);
    }
}
