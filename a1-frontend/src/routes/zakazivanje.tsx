import { useState } from 'react'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { ApiGreska } from '../api/klijent'
import { ponuda, sifarnik, zakazivanja } from '../api/servisi'
import type { OsiguranjeDto, Pacijent, ValutaDto } from '../api/modeli'
import { IzborStavki, MAX_STAVKI, MIN_STAVKI, type Izabrana } from '../components/IzborStavki'
import { Raspored } from '../components/Raspored'
import { rsd } from '../vreme'

export const Route = createFileRoute('/zakazivanje')({
  loader: async () => {
    const [usluge, osiguranja, valute] = await Promise.all([
      ponuda.usluge(),
      sifarnik<OsiguranjeDto, unknown>('osiguranja').sve('Aktivan'),
      sifarnik<ValutaDto, unknown>('valute').sve('Aktivan'),
    ])
    return { usluge, osiguranja, valute }
  },
  component: Zakazivanje,
})

const koraci = ['Usluge i termini', 'Podaci pacijenta', 'Plaćanje'] as const

const prazanPacijent: Pacijent = { ime: '', prezime: '', jmbg: '', datumRodjenja: '', email: '', telefon: '', adresa: '' }

function Zakazivanje() {
  const { usluge, osiguranja, valute } = Route.useLoaderData()
  const navigate = useNavigate()
  const [korak, setKorak] = useState(0)
  const [stavke, setStavke] = useState<Izabrana[]>([])
  const [pacijent, setPacijent] = useState<Pacijent>(prazanPacijent)
  const [emailPotvrda, setEmailPotvrda] = useState('')
  const [osiguranjeId, setOsiguranjeId] = useState<number | null>(null)
  const [brojPolise, setBrojPolise] = useState('')
  const [valutaId, setValutaId] = useState(valute.find((v) => v.kod === 'RSD')?.id ?? valute[0]?.id)
  const [promoKod, setPromoKod] = useState('')
  const [greska, setGreska] = useState<ApiGreska | null>(null)
  const [salje, setSalje] = useState(false)

  const osnovica = stavke.reduce((z, s) => z + s.cenaRsd, 0)
  const osiguranje = osiguranja.find((o) => o.id === osiguranjeId)
  const popust = osiguranje ? Math.round(osnovica * osiguranje.procenatPokrica) / 100 : 0

  const greskaZa = (...kljucevi: string[]) =>
    Object.entries(greska?.polja ?? {})
      .filter(([k]) => kljucevi.some((x) => k.toLowerCase() === x.toLowerCase()))
      .flatMap(([, v]) => v)[0]

  const posalji = async () => {
    setSalje(true); setGreska(null)
    try {
      const odg = await zakazivanja.kreiraj({
        pacijent: { ...pacijent, adresa: pacijent.adresa || null },
        emailPotvrda,
        osiguravajucaKucaId: osiguranjeId,
        brojPolise: osiguranjeId ? brojPolise : null,
        valutaId: valutaId!,
        promoKod: promoKod.trim() || null,
        stavke: stavke.map((s) => ({ uslugaId: s.uslugaId, lekarId: s.lekarId, pocetak: s.pocetak })),
      })
      navigate({ to: '/moje-zakazivanje', search: { kod: odg.kodRezervacije, email: odg.email, novo: true } })
    } catch (e) {
      const g = e instanceof ApiGreska ? e : new ApiGreska(0, 'Server nije dostupan. Pokušajte ponovo za minut.')
      setGreska(g)
      // Vrati korisnika na korak u kome je greška
      const polja = Object.keys(g.polja).map((k) => k.toLowerCase())
      if (polja.some((k) => k.startsWith('stavke'))) setKorak(0)
      else if (polja.some((k) => k.startsWith('pacijent') || k === 'emailpotvrda')) setKorak(1)
    } finally {
      setSalje(false)
    }
  }

  const moze = [
    stavke.length >= MIN_STAVKI,
    !!(pacijent.ime && pacijent.prezime && pacijent.jmbg && pacijent.datumRodjenja && pacijent.email && pacijent.telefon && emailPotvrda),
    !!valutaId && (!osiguranjeId || brojPolise.trim() !== ''),
  ]

  return (
    <div className="grid gap-10 lg:grid-cols-[1fr_22rem]">
      <div>
        <h1 className="text-[clamp(2.75rem,6vw,4.5rem)] leading-[0.95] font-light tracking-[-0.02em] [font-stretch:75%]">
          Složite svoj paket
        </h1>

        {/* Koraci kao traka napretka: popunjen deo je ono što je završeno */}
        <ol className="mt-8 grid grid-cols-3 gap-2" aria-label="Koraci">
          {koraci.map((k, i) => (
            <li key={k} aria-current={i === korak ? 'step' : undefined}>
              <button type="button" disabled={i > korak && !moze.slice(0, i).every(Boolean)}
                onClick={() => setKorak(i)}
                className={`group block w-full text-left disabled:cursor-not-allowed ${i === korak ? 'text-ink' : 'text-muted hover:text-ink disabled:hover:text-muted'}`}>
                <span className={`block h-1 rounded-full transition-colors ${i <= korak ? 'bg-accent' : 'bg-line'}`} />
                <span className="mt-2 flex items-baseline gap-2 text-sm sm:text-base">
                  <span className="tabular-nums">{i + 1}</span>
                  <span className={i === korak ? 'font-bold' : ''}>{k}</span>
                </span>
              </button>
            </li>
          ))}
        </ol>

        <div className="mt-8">
          {korak === 0 && (
            <>
              <IzborStavki usluge={usluge} izabrane={stavke} promeni={setStavke} />
              {greskaZa('Stavke') && <p role="alert" className="mt-4 text-danger">{greskaZa('Stavke')}</p>}
            </>
          )}

          {korak === 1 && (
            <div className="grid max-w-xl gap-4 sm:grid-cols-2">
              <Unos naziv="Ime" v={pacijent.ime} p={(ime) => setPacijent({ ...pacijent, ime })} g={greskaZa('Pacijent.Ime')} autoComplete="given-name" />
              <Unos naziv="Prezime" v={pacijent.prezime} p={(prezime) => setPacijent({ ...pacijent, prezime })} g={greskaZa('Pacijent.Prezime')} autoComplete="family-name" />
              <Unos naziv="JMBG" v={pacijent.jmbg} p={(jmbg) => setPacijent({ ...pacijent, jmbg })} g={greskaZa('Pacijent.Jmbg')} inputMode="numeric" maxLength={13} />
              <Unos naziv="Datum rođenja" tip="date" v={pacijent.datumRodjenja} p={(datumRodjenja) => setPacijent({ ...pacijent, datumRodjenja })} g={greskaZa('Pacijent.DatumRodjenja')} />
              <Unos naziv="Email" tip="email" v={pacijent.email} p={(email) => setPacijent({ ...pacijent, email })} g={greskaZa('Pacijent.Email')} autoComplete="email" />
              <Unos naziv="Ponovite email" tip="email" v={emailPotvrda} p={setEmailPotvrda} g={greskaZa('EmailPotvrda')} autoComplete="off" />
              <Unos naziv="Telefon" tip="tel" v={pacijent.telefon} p={(telefon) => setPacijent({ ...pacijent, telefon })} g={greskaZa('Pacijent.Telefon')} autoComplete="tel" />
              <Unos naziv="Adresa" obavezno={false} v={pacijent.adresa ?? ''} p={(adresa) => setPacijent({ ...pacijent, adresa })} g={greskaZa('Pacijent.Adresa')} autoComplete="street-address" />
              <p className="text-sm text-muted sm:col-span-2">
                Na ovaj email vežemo rezervaciju: uz kod rezervacije on vam treba da pregledate, izmenite ili otkažete termine.
              </p>
            </div>
          )}

          {korak === 2 && (
            <div className="max-w-xl space-y-6">
              <fieldset>
                <legend className="mb-2 font-bold">Zdravstveno osiguranje</legend>
                <div className="space-y-1.5">
                  {[{ id: null, naziv: 'Plaćam sam', procenatPokrica: 0 }, ...osiguranja].map((o) => (
                    <label key={o.id ?? 'ne'} className="flex cursor-pointer items-center gap-3">
                      <input type="radio" name="osiguranje" checked={osiguranjeId === o.id}
                        onChange={() => setOsiguranjeId(o.id)} className="size-4 accent-[var(--color-accent)]" />
                      <span>{o.naziv}</span>
                      {o.id && <span className="text-sm text-muted">pokriva {o.procenatPokrica}%</span>}
                    </label>
                  ))}
                </div>
              </fieldset>
              {osiguranjeId && (
                <Unos naziv="Broj polise" v={brojPolise} p={setBrojPolise} g={greskaZa('BrojPolise')} />
              )}
              <label className="block">
                <span className="mb-1 block font-bold">Valuta plaćanja</span>
                <select value={valutaId} onChange={(e) => setValutaId(Number(e.target.value))}
                  className="w-full rounded-md border border-line bg-paper px-3 py-2 sm:w-64">
                  {valute.map((v) => <option key={v.id} value={v.id}>{v.kod} – {v.naziv}</option>)}
                </select>
                <span className="mt-1 block text-sm text-muted">Iznos se preračunava po srednjem kursu NBS na dan zakazivanja.</span>
              </label>
              <Unos naziv="Promo-kod" obavezno={false} v={promoKod} p={(v) => setPromoKod(v.toUpperCase())} g={greskaZa('PromoKod')}
                pomoc="Ako imate kod sa prethodnog zakazivanja, ostvarujete 10% popusta." />
            </div>
          )}
        </div>

        {greska && !Object.keys(greska.polja).length && (
          <p role="alert" className="mt-6 rounded-md border border-danger/30 bg-danger/5 px-3 py-2 text-danger">{greska.message}</p>
        )}

        <div className="mt-8 flex gap-3">
          {korak > 0 && (
            <button type="button" onClick={() => setKorak(korak - 1)}
              className="rounded-full border border-line-strong px-5 py-2.5 hover:border-ink">Nazad</button>
          )}
          {korak < 2 ? (
            <button type="button" disabled={!moze[korak]} onClick={() => setKorak(korak + 1)}
              className="rounded-full bg-accent-fill px-6 py-2.5 font-bold text-white hover:bg-accent-press disabled:bg-line disabled:text-muted">
              Dalje
            </button>
          ) : (
            <button type="button" disabled={!moze[2] || salje} onClick={posalji}
              className="rounded-full bg-accent-fill px-6 py-2.5 font-bold text-white hover:bg-accent-press disabled:opacity-50">
              {salje ? 'Šaljem…' : 'Zakaži paket'}
            </button>
          )}
        </div>
        {korak === 0 && stavke.length < MIN_STAVKI && (
          <p className="mt-2 text-sm text-muted">Paket čine najmanje {MIN_STAVKI} usluge.</p>
        )}
      </div>

      <aside className="self-start rounded-2xl border border-line bg-paper p-5 lg:sticky lg:top-6">
        <div className="flex items-baseline justify-between gap-3">
          <h2 className="text-2xl font-normal [font-stretch:80%]">Vaš dan u klinici</h2>
          <span className="text-sm text-muted tabular-nums">{stavke.length} od {MAX_STAVKI}</span>
        </div>
        <div className="mt-4 border-t border-line pt-4">
          <Raspored stavke={stavke} ukloni={korak === 0 ? (id) => setStavke(stavke.filter((s) => s.uslugaId !== id)) : undefined} />
        </div>
        {stavke.length > 0 && (
          <dl className="mt-5 space-y-1 border-t border-line pt-4 tabular-nums">
            <div className="flex justify-between"><dt>Usluge</dt><dd>{rsd(osnovica)}</dd></div>
            {osiguranje && (
              <div className="flex justify-between text-ok"><dt>{osiguranje.naziv} (−{osiguranje.procenatPokrica}%)</dt><dd>−{rsd(popust)}</dd></div>
            )}
            <div className="flex items-baseline justify-between pt-2"><dt className="font-bold">Okvirno</dt>
              <dd className="font-display text-3xl [font-stretch:80%]">{rsd(osnovica - popust)}</dd></div>
            <p className="pt-1 text-sm text-muted">Promo-popust i iznos u valuti dobijate u potvrdi.</p>
          </dl>
        )}
      </aside>
    </div>
  )
}

function Unos({ naziv, v, p, g, tip = 'text', obavezno = true, pomoc, ...ostalo }: {
  naziv: string; v: string; p: (v: string) => void; g?: string; tip?: string; obavezno?: boolean; pomoc?: string
} & Omit<React.InputHTMLAttributes<HTMLInputElement>, 'value' | 'onChange'>) {
  const id = `u-${naziv}`
  return (
    <div>
      <label htmlFor={id} className="mb-1 block font-bold">
        {naziv}{!obavezno && <span className="font-normal text-muted"> (nije obavezno)</span>}
      </label>
      <input id={id} type={tip} value={v} onChange={(e) => p(e.target.value)} aria-invalid={!!g}
        aria-describedby={g || pomoc ? `${id}-opis` : undefined}
        className="w-full rounded-md border border-line bg-paper px-3 py-2 aria-[invalid=true]:border-danger" {...ostalo} />
      {(g || pomoc) && <p id={`${id}-opis`} className={`mt-1 text-sm ${g ? 'text-danger' : 'text-muted'}`}>{g ?? pomoc}</p>}
    </div>
  )
}
