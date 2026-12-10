import { useEffect, useState } from 'react'
import { createFileRoute } from '@tanstack/react-router'
import { ApiGreska } from '../api/klijent'
import { ponuda, zakazivanja } from '../api/servisi'
import type { PonudaUsluge, Zakazivanje } from '../api/modeli'
import { IzborStavki, MIN_STAVKI, type Izabrana } from '../components/IzborStavki'
import { Raspored } from '../components/Raspored'
import { QrKod } from '../components/QrKod'
import { Status } from '../components/Status'
import { datumDan, iznos, lokalniDan, rsd, sat } from '../vreme'

type Pretraga = { kod?: string; email?: string; novo?: boolean }

export const Route = createFileRoute('/moje-zakazivanje')({
  validateSearch: (s: Record<string, unknown>): Pretraga => ({
    kod: typeof s.kod === 'string' ? s.kod : undefined,
    email: typeof s.email === 'string' ? s.email : undefined,
    novo: s.novo === true || s.novo === 'true' ? true : undefined,
  }),
  component: MojeZakazivanje,
})

function MojeZakazivanje() {
  const pretraga = Route.useSearch()
  const navigate = Route.useNavigate()
  const [kod, setKod] = useState(pretraga.kod ?? '')
  const [email, setEmail] = useState(pretraga.email ?? '')

  const trazi = (e: React.FormEvent) => {
    e.preventDefault()
    navigate({ search: { kod: kod.trim().toUpperCase(), email: email.trim() } })
  }

  return (
    <>
      <h1 className="text-3xl font-bold sm:text-4xl">Moje zakazivanje</h1>
      {!pretraga.novo && (
        <form onSubmit={trazi} className="mt-6 flex flex-wrap items-end gap-3">
          <label>
            <span className="mb-1 block font-bold">Kod rezervacije</span>
            <input value={kod} onChange={(e) => setKod(e.target.value)} placeholder="npr. 3GBU-SW3P" required
              className="w-44 rounded-md border border-line bg-paper px-3 py-2 uppercase tabular-nums" />
          </label>
          <label>
            <span className="mb-1 block font-bold">Email</span>
            <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required
              className="w-64 rounded-md border border-line bg-paper px-3 py-2" />
          </label>
          <button className="rounded-md bg-accent-fill px-5 py-2 font-bold text-white hover:bg-accent-press">Prikaži</button>
        </form>
      )}
      {pretraga.kod && pretraga.email && (
        <Detalji key={`${pretraga.kod}|${pretraga.email}`} kod={pretraga.kod} email={pretraga.email} novo={!!pretraga.novo} />
      )}
    </>
  )
}

function Detalji({ kod, email, novo }: { kod: string; email: string; novo: boolean }) {
  const [z, setZ] = useState<Zakazivanje | null>(null)
  const [greska, setGreska] = useState<string | null>(null)
  const [rezim, setRezim] = useState<'pregled' | 'izmena' | 'otkazivanje'>('pregled')

  // Create je asinhron (queue + worker): dok je zahtev „u obradi“, proveravamo ponovo na 1,5 s
  useEffect(() => {
    let tajmer: number | undefined
    let ziv = true
    const ucitaj = () =>
      zakazivanja.procitaj(kod, email)
        .then((r) => {
          if (!ziv) return
          setZ(r); setGreska(null)
          if (r.status === 'UObradi') tajmer = window.setTimeout(ucitaj, 1500)
        })
        .catch((e: Error) => ziv && setGreska(e.message))
    ucitaj()
    return () => { ziv = false; window.clearTimeout(tajmer) }
  }, [kod, email])

  if (greska) return <p role="alert" className="mt-8 rounded-md border border-danger/30 bg-danger/5 px-3 py-2 text-danger">{greska}</p>
  if (!z) return <p className="mt-8 text-muted">Učitavanje…</p>

  return (
    <div className="mt-8 grid gap-10 lg:grid-cols-[1fr_22rem]">
      <div>
        <div className="flex flex-wrap items-center gap-3">
          <p className="font-display text-3xl font-bold tracking-wide tabular-nums">{z.kodRezervacije}</p>
          <Status status={z.status} />
        </div>
        <Poruka z={z} novo={novo} email={email} />
        {z.status === 'Aktivno' && <div className="mt-6"><QrKod kod={z.kodRezervacije} /></div>}

        {rezim === 'izmena' ? (
          <Izmena z={z} email={email} gotovo={(novo) => { if (novo) setZ(novo); setRezim('pregled') }} />
        ) : (
          z.stavke.length > 0 && (
            <div className="mt-8 max-w-xl">
              <h2 className="text-xl font-bold">Termini</h2>
              <div className="mt-3 border-t border-line pt-4"><Raspored stavke={z.stavke} /></div>
            </div>
          )
        )}

        {rezim === 'otkazivanje' && (
          <Otkazivanje kod={kod} email={email} gotovo={(novo) => { if (novo) setZ(novo); setRezim('pregled') }} />
        )}

        {rezim === 'pregled' && z.status === 'Aktivno' && (
          z.mozeSeMenjati ? (
            <div className="mt-8 flex flex-wrap items-center gap-3">
              <button onClick={() => setRezim('izmena')}
                className="rounded-md border border-accent px-4 py-2 font-bold text-accent hover:bg-accent-soft">Promeni termine</button>
              <button onClick={() => setRezim('otkazivanje')}
                className="rounded-md border border-line px-4 py-2 text-muted hover:border-danger hover:text-danger">Otkaži zakazivanje</button>
              {z.rokZaIzmenu && (
                <p className="w-full text-sm text-muted">Izmena i otkazivanje mogući su do {datumDan(z.rokZaIzmenu)} u {sat(z.rokZaIzmenu)}.</p>
              )}
            </div>
          ) : (
            <p className="mt-8 text-muted">Rok za izmenu i otkazivanje je prošao (24 sata pre prvog termina).</p>
          )
        )}
      </div>

      {z.obracun && (
        <aside className="self-start">
          <h2 className="text-xl font-bold">Obračun</h2>
          <dl className="mt-3 space-y-1 border-t border-line pt-4 tabular-nums">
            <div className="flex justify-between"><dt>Usluge</dt><dd>{rsd(z.obracun.osnovicaRsd)}</dd></div>
            {z.obracun.popustOsiguranjeRsd > 0 && (
              <div className="flex justify-between text-ok"><dt>{z.osiguravajucaKuca}</dt><dd>−{rsd(z.obracun.popustOsiguranjeRsd)}</dd></div>
            )}
            {z.obracun.popustPromoRsd > 0 && (
              <div className="flex justify-between text-ok"><dt>Promo-kod {z.iskorisceniPromoKod}</dt><dd>−{rsd(z.obracun.popustPromoRsd)}</dd></div>
            )}
            <div className="flex justify-between pt-1 text-lg font-bold"><dt>Ukupno</dt><dd>{rsd(z.obracun.ukupnoRsd)}</dd></div>
            {z.obracun.valuta !== 'RSD' && (
              <>
                <div className="flex justify-between text-lg font-bold"><dt>Za plaćanje</dt><dd>{iznos(z.obracun.ukupnoValuta)} {z.obracun.valuta}</dd></div>
                <p className="text-sm text-muted">Srednji kurs NBS: 1 {z.obracun.valuta} = {iznos(z.obracun.kurs, 4)} RSD</p>
              </>
            )}
          </dl>
          {z.generisaniPromoKod && (
            <div className="mt-6 border-2 border-dashed border-accent p-4">
              <p className="text-sm">Vaš kod za sledeće zakazivanje</p>
              <p className="font-display text-2xl font-bold tracking-wider">{z.generisaniPromoKod.kod}</p>
              <p className="text-sm text-muted">
                {z.generisaniPromoKod.status === 'Vazeci'
                  ? `${z.generisaniPromoKod.procenatPopusta}% popusta, važi do ${datumDan(z.generisaniPromoKod.vaziDo)}.`
                  : z.generisaniPromoKod.status === 'Iskoriscen' ? 'Kod je iskorišćen.' : 'Kod više ne važi.'}
              </p>
            </div>
          )}
        </aside>
      )}
    </div>
  )
}

function Poruka({ z, novo, email }: { z: Zakazivanje; novo: boolean; email: string }) {
  const okvir = 'mt-4 max-w-xl rounded-md border px-4 py-3'
  switch (z.status) {
    case 'UObradi':
      return (
        <div role="status" className={`${okvir} border-amber/30 bg-amber-soft`}>
          <p className="font-bold">Proveravamo termine…</p>
          <p className="text-sm">Zahtev je primljen. Za nekoliko sekundi znaćemo da li su svi termini još slobodni.</p>
        </div>
      )
    case 'Aktivno':
      return (
        <div role="status" className={`${okvir} border-ok/30 bg-ok-soft`}>
          <p className="font-bold">{novo ? 'Paket je zakazan.' : 'Zakazivanje je potvrđeno.'}</p>
          <p className="text-sm">Sačuvajte kod rezervacije. Uz email {email} on vam treba za izmenu ili otkazivanje.</p>
        </div>
      )
    case 'Odbijeno':
      return (
        <div role="alert" className={`${okvir} border-danger/30 bg-danger/5`}>
          <p className="font-bold text-danger">Zakazivanje nije prošlo.</p>
          <p className="text-sm">{z.razlogOdbijanja}</p>
          <p className="mt-1 text-sm">Izaberite druge termine i pošaljite zahtev ponovo.</p>
        </div>
      )
    case 'Otkazano':
      return (
        <div className={`${okvir} border-line bg-paper`}>
          <p className="font-bold">Zakazivanje je otkazano.{z.otkazanoU ? ` Datum otkazivanja: ${datumDan(z.otkazanoU)}.` : ''}</p>
        </div>
      )
  }
}

function Izmena({ z, email, gotovo }: { z: Zakazivanje; email: string; gotovo: (z?: Zakazivanje) => void }) {
  const [usluge, setUsluge] = useState<PonudaUsluge[] | null>(null)
  const [stavke, setStavke] = useState<Izabrana[]>(() => z.stavke.map((s) => ({ ...s })))
  const [greska, setGreska] = useState<string | null>(null)
  const [salje, setSalje] = useState(false)

  useEffect(() => { ponuda.usluge().then(setUsluge) }, [])

  const sacuvaj = async () => {
    setSalje(true); setGreska(null)
    try {
      gotovo(await zakazivanja.izmeni(z.kodRezervacije, email,
        stavke.map((s) => ({ uslugaId: s.uslugaId, lekarId: s.lekarId, pocetak: s.pocetak }))))
    } catch (e) {
      setGreska(e instanceof ApiGreska ? e.message : 'Server nije dostupan.')
    } finally {
      setSalje(false)
    }
  }

  return (
    <div className="mt-8 grid gap-8 xl:grid-cols-[1fr_20rem]">
      <div>
        <h2 className="text-xl font-bold">Promena termina</h2>
        <p className="mt-1 text-sm text-muted">Uklonite uslugu iz novog rasporeda pa joj izaberite drugi termin, ili dodajte novu uslugu.</p>
        <div className="mt-4">
          {usluge ? <IzborStavki usluge={usluge} izabrane={stavke} promeni={setStavke} pocetniDatum={lokalniDan(z.stavke[0].pocetak)} />
            : <p className="text-muted">Učitavanje…</p>}
        </div>
      </div>
      <div>
        <h3 className="font-bold">Novi raspored</h3>
        <div className="mt-2 border-t border-line pt-3">
          <Raspored stavke={stavke} ukloni={(id) => setStavke(stavke.filter((s) => s.uslugaId !== id))} />
        </div>
        {greska && <p role="alert" className="mt-4 rounded-md border border-danger/30 bg-danger/5 px-3 py-2 text-danger">{greska}</p>}
        <div className="mt-5 flex gap-3">
          <button disabled={salje || stavke.length < MIN_STAVKI} onClick={sacuvaj}
            className="rounded-md bg-accent-fill px-4 py-2 font-bold text-white hover:bg-accent-press disabled:opacity-50">
            {salje ? 'Čuvam…' : 'Sačuvaj promene'}
          </button>
          <button onClick={() => gotovo()} className="rounded-md border border-line px-4 py-2 hover:border-ink">Odustani</button>
        </div>
        <p className="mt-2 text-sm text-muted">Cena se ponovo računa po važećem cenovniku i današnjem kursu.</p>
      </div>
    </div>
  )
}

function Otkazivanje({ kod, email, gotovo }: { kod: string; email: string; gotovo: (z?: Zakazivanje) => void }) {
  const [greska, setGreska] = useState<string | null>(null)
  const [salje, setSalje] = useState(false)

  const otkazi = async () => {
    setSalje(true); setGreska(null)
    try { gotovo(await zakazivanja.otkazi(kod, email)) }
    catch (e) { setGreska(e instanceof ApiGreska ? e.message : 'Server nije dostupan.') }
    finally { setSalje(false) }
  }

  return (
    <div role="alertdialog" aria-labelledby="otkaz-naslov" className="mt-8 max-w-xl border-2 border-danger/40 bg-paper p-5">
      <h2 id="otkaz-naslov" className="text-xl font-bold">Otkazati ceo paket?</h2>
      <p className="mt-1">Svi termini se oslobađaju. Promo-kod dobijen ovim zakazivanjem prestaje da važi ako ga još niste iskoristili.</p>
      {greska && <p role="alert" className="mt-3 text-danger">{greska}</p>}
      <div className="mt-4 flex gap-3">
        <button disabled={salje} onClick={otkazi}
          className="rounded-md bg-danger px-4 py-2 font-bold text-mist hover:bg-ink disabled:opacity-50">
          {salje ? 'Otkazujem…' : 'Otkaži zakazivanje'}
        </button>
        <button onClick={() => gotovo()} className="rounded-md border border-line px-4 py-2 hover:border-ink">Zadrži termine</button>
      </div>
    </div>
  )
}
