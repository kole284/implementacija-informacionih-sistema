import { useLayoutEffect, useRef, useState } from 'react'
import { Link, createFileRoute } from '@tanstack/react-router'
import { zahtev } from '../api/klijent'

type Usluga = { id: number; naziv: string; opis: string | null; trajanjeMin: number; cenaRsd: number }

export const Route = createFileRoute('/')({
  loader: () => zahtev<Usluga[]>('/ponuda/usluge'),
  component: Pocetna,
})

const rsd = new Intl.NumberFormat('sr-RS', { maximumFractionDigits: 0 })

function Pocetna() {
  const usluge = Route.useLoaderData()
  return (
    <>
      <section className="pt-6 sm:pt-12">
        <h1 className="max-w-4xl text-[clamp(3.25rem,9vw,7.25rem)] leading-[0.92] font-light tracking-[-0.02em] [font-stretch:75%]">
          Više pregleda.<br />Jedan dolazak.
        </h1>
        <p className="mt-6 max-w-xl text-lg text-muted">
          Izaberite od 2 do 6 usluga, lekare i termine koji vam odgovaraju. Termini se nižu jedan za drugim,
          a uz potvrdu dobijate promo-kod za sledeće zakazivanje.
        </p>
        <div className="mt-8 flex flex-wrap items-center gap-3">
          <Link to="/zakazivanje"
            className="rounded-full bg-accent-fill px-6 py-3 font-bold text-white hover:bg-accent-press">
            Zakaži paket
          </Link>
          <Link to="/moje-zakazivanje"
            className="rounded-full border border-line-strong px-6 py-3 font-bold text-ink hover:border-ink">
            Imam kod rezervacije
          </Link>
        </div>
      </section>

      {usluge.length >= 3 && <Puls usluge={usluge.slice(0, 3)} />}

      <section className="mt-6">
        <div className="flex flex-wrap items-baseline justify-between gap-x-6 gap-y-1">
          <h2 className="text-3xl font-normal [font-stretch:80%]">Usluge i cene</h2>
          <p className="text-sm text-muted">Cene iz važećeg cenovnika, pre popusta osiguranja i promo-koda.</p>
        </div>
        <ul className="mt-5 divide-y divide-line border-y border-line">
          {usluge.map((u) => (
            <li key={u.id} className="grid grid-cols-[1fr_auto] items-baseline gap-x-6 gap-y-1 px-2 py-5 hover:bg-paper sm:grid-cols-[1fr_6rem_9rem]">
              <div>
                <p className="font-display text-[1.35rem] leading-tight [font-stretch:85%]">{u.naziv}</p>
                {u.opis && <p className="mt-1 max-w-prose text-sm text-muted">{u.opis}</p>}
              </div>
              <span className="text-sm text-muted tabular-nums max-sm:col-start-1 max-sm:row-start-2">{u.trajanjeMin} min</span>
              <span className="text-right font-bold tabular-nums max-sm:row-start-1 max-sm:col-start-2">{rsd.format(u.cenaRsd)} RSD</span>
            </li>
          ))}
        </ul>
      </section>
    </>
  )
}

/* ── Linija pulsa ─────────────────────────────────────────────────────────────
   Primer paketa iz stvarne ponude: svaki otkucaj je jedan termin, redom kako bi
   se nizali u jednom dolasku (trajanje + 15 min razmaka, kao u pravilima). */

const VISINA = 150
const OSNOVA = 112
const POLOZAJI = [0.24, 0.52, 0.8]

function otkucaj(x: number) {
  // P talas, QRS kompleks, T talas – oko tačke x (u pikselima, bez rastezanja)
  return [
    `L${x - 46},${OSNOVA}`, `Q${x - 38},${OSNOVA - 12} ${x - 30},${OSNOVA}`,
    `L${x - 10},${OSNOVA}`, `L${x - 5},${OSNOVA + 10}`, `L${x},${OSNOVA - 92}`, `L${x + 6},${OSNOVA + 22}`, `L${x + 12},${OSNOVA}`,
    `L${x + 26},${OSNOVA}`, `Q${x + 40},${OSNOVA - 20} ${x + 54},${OSNOVA}`,
  ].join(' ')
}

const putanja = (w: number) => `M0,${OSNOVA} ${POLOZAJI.map((p) => otkucaj(p * w)).join(' ')} L${w},${OSNOVA}`

function satnica(usluge: Usluga[]) {
  let min = 8 * 60 + 30
  return usluge.map((u) => {
    const vreme = `${String(Math.floor(min / 60)).padStart(2, '0')}:${String(min % 60).padStart(2, '0')}`
    min += Math.ceil((u.trajanjeMin + 15) / 5) * 5
    return vreme
  })
}

function Puls({ usluge }: { usluge: Usluga[] }) {
  const vremena = satnica(usluge)
  const okvir = useRef<HTMLElement>(null)
  const [w, setW] = useState(1200)
  useLayoutEffect(() => {
    const ro = new ResizeObserver(([e]) => setW(Math.round(e.contentRect.width)))
    ro.observe(okvir.current!)
    return () => ro.disconnect()
  }, [])
  return (
    <figure ref={okvir} className="relative left-1/2 mt-14 w-screen -translate-x-1/2" aria-label="Primer paketa: tri termina u jednom dolasku">
      <svg width={w} height={VISINA} viewBox={`0 0 ${w} ${VISINA}`} className="block" aria-hidden>
        <path d={putanja(w)} pathLength={1} className="puls" fill="none" stroke="var(--color-accent)" strokeWidth={2}
          strokeLinejoin="round" strokeLinecap="round" />
      </svg>
      <div className="relative mx-auto h-16 max-w-none">
        {usluge.map((u, i) => (
          <figcaption key={u.id} className="puls-oznaka absolute top-0 w-24 -translate-x-1/2 text-center sm:w-44"
            style={{ left: `${POLOZAJI[i] * 100}%`, animationDelay: `${0.25 + POLOZAJI[i] * 1.6}s` }}>
            <span className="block font-bold text-accent tabular-nums">{vremena[i]}</span>
            <span className="block text-xs leading-snug text-muted sm:text-sm">{u.naziv}</span>
          </figcaption>
        ))}
      </div>
    </figure>
  )
}
