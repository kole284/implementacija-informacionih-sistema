import { useCallback, useEffect, useRef, useState } from 'react'
import { createFileRoute } from '@tanstack/react-router'
import { A1_ADMIN_URL, ucitajIzvestaj, type Grupisanje, type Izvestaj } from '../api'
import { Grafikon } from '../Grafikon'
import { useOsvezavanja, type StanjeVeze } from '../osvezavanja'
import { danas, danUNedelji, kratko, pomeri, rsd, sat } from '../vreme'

type Pretraga = { grupisanje: Grupisanje; dana: number }
const PERIODI = [7, 14, 30] as const

export const Route = createFileRoute('/')({
  // Filteri žive u URL-u – izveštaj može da se podeli linkom
  validateSearch: (s: Record<string, unknown>): Pretraga => ({
    grupisanje: s.grupisanje === 'DatumTermina' ? 'DatumTermina' : 'DatumZakazivanja',
    dana: PERIODI.includes(Number(s.dana) as 7) ? Number(s.dana) : 14,
  }),
  component: Portal,
})

/** Zakazivanja gledamo unazad (do danas), termine unapred (od danas). */
function opseg({ grupisanje, dana }: Pretraga) {
  const t = danas()
  return grupisanje === 'DatumZakazivanja' ? { od: pomeri(t, -(dana - 1)), do: t } : { od: t, do: pomeri(t, dana - 1) }
}

function Portal() {
  const pretraga = Route.useSearch()
  const navigate = Route.useNavigate()
  const [izvestaj, setIzvestaj] = useState<Izvestaj | null>(null)
  const [greska, setGreska] = useState<string | null>(null)
  const [ucitava, setUcitava] = useState(false)
  const [osvezeno, setOsvezeno] = useState<Date | null>(null)
  const [novi, setNovi] = useState<Set<string>>(new Set())
  const prethodni = useRef<Izvestaj | null>(null)

  const ucitaj = useCallback(async () => {
    const { od, do: doDana } = opseg(pretraga)
    setUcitava(true)
    try {
      const r = await ucitajIzvestaj(pretraga.grupisanje, od, doDana)
      // Koji dani su se promenili od prošlog učitavanja istog pogleda – njih kratko istaknemo
      const pre = prethodni.current
      if (pre && pre.od === r.od && pre.grupisanje === r.grupisanje) {
        setNovi(new Set(r.dani.filter((d, i) => pre.dani[i] && pre.dani[i].zakazano + pre.dani[i].otkazano !== d.zakazano + d.otkazano)
          .map((d) => d.datum)))
      } else setNovi(new Set())
      prethodni.current = r
      setIzvestaj(r); setGreska(null); setOsvezeno(new Date())
    } catch (e) {
      setGreska(e instanceof Error ? e.message : 'Izveštaj nije dostupan.')
    } finally {
      setUcitava(false)
    }
  }, [pretraga])

  useEffect(() => { ucitaj() }, [ucitaj])
  const veza = useOsvezavanja(ucitaj)

  const unapred = pretraga.grupisanje === 'DatumTermina'

  return (
    <>
      <header className="border-b border-line">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-x-6 gap-y-2 px-5 py-4">
          <p className="flex items-center gap-2 font-display text-xl font-semibold tracking-tight [font-stretch:80%]">
            <svg width="22" height="16" viewBox="0 0 22 16" aria-hidden className="text-accent">
              <path d="M1 10h5l2-6 3 10 2.5-7 1.5 3H21" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
            </svg>
            Izveštaji klinike Vračar
          </p>
          <div className="flex items-center gap-6">
            <Veza stanje={veza} osvezeno={osvezeno} />
            <a href={A1_ADMIN_URL} className="text-sm text-muted underline-offset-4 hover:text-ink hover:underline">
              Administracija
            </a>
          </div>
        </div>
      </header>

    <main className="mx-auto max-w-6xl px-5 py-8">
      <h1 className="pt-4 text-[clamp(2.75rem,6vw,4.5rem)] leading-[0.95] font-light tracking-[-0.02em] [font-stretch:75%]">
        Custom paketi po danima
      </h1>

      {/* Filteri: jedan red iznad svega što filtriraju */}
      <div className="mt-8 flex flex-wrap items-center gap-x-6 gap-y-3">
        <Segment naziv="Prikaži po"
          opcije={[['DatumZakazivanja', 'danu zakazivanja'], ['DatumTermina', 'danu termina']]}
          vrednost={pretraga.grupisanje}
          promeni={(grupisanje) => navigate({ search: { ...pretraga, grupisanje: grupisanje as Grupisanje } })} />
        <Segment naziv={unapred ? 'Narednih' : 'Poslednjih'}
          opcije={PERIODI.map((p) => [String(p), `${p} dana`])}
          vrednost={String(pretraga.dana)}
          promeni={(d) => navigate({ search: { ...pretraga, dana: Number(d) } })} />
      </div>

      {greska && !izvestaj && (
        <p role="alert" className="mt-8 rounded-xl border border-danger/30 bg-danger/5 px-4 py-3 text-danger">
          {greska} Proverite da li je A2 backend pokrenut na portu 5252.
        </p>
      )}

      {izvestaj && (
        <div className={`transition-opacity ${ucitava ? 'opacity-60' : ''}`}>
          <p className="mt-8 max-w-3xl text-lg text-muted">
            {izvestaj.ukupnoZakazano === 0
              ? <>Od {kratko(izvestaj.od)} do {kratko(izvestaj.do)} nema zakazanih paketa{unapred ? ' sa terminom' : ''}.</>
              : <>Od {kratko(izvestaj.od)} do {kratko(izvestaj.do)}, po {unapred ? 'danu prvog termina' : 'danu zakazivanja'}.
                  Odbijeni zahtevi nisu uračunati: nikad nisu postali zakazivanja.</>}
          </p>

          {/* Ukupni brojevi; crtice u boji su ujedno legenda grafikona ispod */}
          <dl className="mt-8 grid grid-cols-2 border-y border-line sm:grid-cols-4">
            <Ukupno naziv="Zakazano" vrednost={String(izvestaj.ukupnoZakazano)} />
            <Ukupno naziv="Aktivno" vrednost={String(izvestaj.ukupnoAktivno)} boja="var(--color-serija-aktivno)" />
            <Ukupno naziv="Otkazano" vrednost={String(izvestaj.ukupnoOtkazano)} boja="var(--color-serija-otkazano)" />
            <Ukupno naziv="Prihod od aktivnih" vrednost={rsd(izvestaj.ukupnoPrihodRsd)} />
          </dl>

          <figure className="mt-6 rounded-2xl border border-line p-4 sm:p-6">
            <figcaption className="font-bold">
              Broj paketa po {unapred ? 'danu prvog termina' : 'danu zakazivanja'}
            </figcaption>
            <div className="mt-3"><Grafikon dani={izvestaj.dani} novi={novi} /></div>
          </figure>

          <Tabela izvestaj={izvestaj} novi={novi} />
        </div>
      )}
    </main>
    </>
  )
}


function Veza({ stanje, osvezeno }: { stanje: StanjeVeze; osvezeno: Date | null }) {
  const opis = { uzivo: 'Uživo', povezivanje: 'Povezujem se…', prekinuto: 'Veza prekinuta' }[stanje]
  const boja = { uzivo: 'bg-serija-aktivno', povezivanje: 'bg-amber', prekinuto: 'bg-danger' }[stanje]
  return (
    <p className="flex items-center gap-2 text-sm text-muted" aria-live="polite">
      <span className="relative flex size-2.5" aria-hidden>
        {stanje === 'uzivo' && <span className={`veza-puls absolute inset-0 rounded-full ${boja}`} />}
        <span className={`relative size-2.5 rounded-full ${boja}`} />
      </span>
      <span className="font-bold text-ink">{opis}</span>
      {osvezeno && <span>Osveženo u {sat(osvezeno)}</span>}
    </p>
  )
}

function Segment({ naziv, opcije, vrednost, promeni }: {
  naziv: string; opcije: string[][]; vrednost: string; promeni: (v: string) => void
}) {
  return (
    <div role="radiogroup" aria-label={naziv} className="flex items-center gap-2">
      <span className="text-sm text-muted">{naziv}</span>
      <div className="flex rounded-full border border-line bg-paper p-0.5">
        {opcije.map(([v, tekst]) => (
          <button key={v} role="radio" aria-checked={v === vrednost} onClick={() => promeni(v)}
            className={`rounded-full px-3.5 py-1.5 text-sm ${v === vrednost ? 'bg-ink font-bold text-mist' : 'text-muted hover:text-ink'}`}>
            {tekst}
          </button>
        ))}
      </div>
    </div>
  )
}

function Ukupno({ naziv, vrednost, boja }: { naziv: string; vrednost: string; boja?: string }) {
  return (
    <div className="border-line px-1 py-4 not-first:border-l max-sm:nth-3:border-l-0 max-sm:nth-[n+3]:border-t sm:px-5 sm:first:pl-1">
      <dt className="flex items-center gap-2 text-sm text-muted">
        {boja && <span className="h-0.5 w-4 rounded" style={{ background: boja }} aria-hidden />}
        {naziv}
      </dt>
      <dd className="mt-1 font-display text-[clamp(2rem,4vw,3rem)] leading-none font-light tabular-nums [font-stretch:75%]">{vrednost}</dd>
    </div>
  )
}

function Tabela({ izvestaj, novi }: { izvestaj: Izvestaj; novi: Set<string> }) {
  const [sviDani, setSviDani] = useState(false)
  const redovi = sviDani ? izvestaj.dani : izvestaj.dani.filter((d) => d.zakazano > 0)
  return (
    <section className="mt-8">
      <div className="flex flex-wrap items-baseline justify-between gap-3">
        <h2 className="text-2xl font-normal [font-stretch:80%]">Po danima</h2>
        <label className="flex items-center gap-2 text-sm text-muted">
          <input type="checkbox" checked={sviDani} onChange={(e) => setSviDani(e.target.checked)}
            className="accent-[var(--color-accent)]" />
          Prikaži i dane bez paketa
        </label>
      </div>
      {redovi.length === 0 ? (
        <p className="mt-3 text-muted">U ovom periodu nema dana sa zakazanim paketima.</p>
      ) : (
        <div className="mt-3 overflow-x-auto">
          <table className="w-full border-collapse text-left tabular-nums">
            <thead>
              <tr className="border-y border-line text-sm text-muted">
                <th className="px-4 py-3 font-normal">Dan</th>
                <th className="px-4 py-3 text-right font-normal">Zakazano</th>
                <th className="px-4 py-3 text-right font-normal">Aktivno</th>
                <th className="px-4 py-3 text-right font-normal">Otkazano</th>
                <th className="px-4 py-3 text-right font-normal">Prihod</th>
              </tr>
            </thead>
            <tbody>
              {redovi.map((d) => (
                <tr key={d.datum} className={`border-b border-line hover:bg-paper ${novi.has(d.datum) ? 'bg-accent-soft' : ''}`}>
                  <td className="px-4 py-3"><span className="inline-block w-9 text-muted">{danUNedelji(d.datum)}</span>{kratko(d.datum)}</td>
                  <td className="px-4 py-3 text-right font-bold">{d.zakazano}</td>
                  <td className="px-4 py-3 text-right">{d.aktivno}</td>
                  <td className="px-4 py-3 text-right">{d.otkazano}</td>
                  <td className="px-4 py-3 text-right">{rsd(d.prihodRsd)}</td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr className="border-b border-line-strong font-bold">
                <td className="px-4 py-3">Ukupno</td>
                <td className="px-4 py-3 text-right">{izvestaj.ukupnoZakazano}</td>
                <td className="px-4 py-3 text-right">{izvestaj.ukupnoAktivno}</td>
                <td className="px-4 py-3 text-right">{izvestaj.ukupnoOtkazano}</td>
                <td className="px-4 py-3 text-right">{rsd(izvestaj.ukupnoPrihodRsd)}</td>
              </tr>
            </tfoot>
          </table>
        </div>
      )}
    </section>
  )
}
