import { useLayoutEffect, useRef, useState } from 'react'
import type { Dan } from './api'
import { dugo, kratko, rsd } from './vreme'

const VISINA = 280
const M = { gore: 20, levo: 34, desno: 8, dole: 28 }
const RAZMAK = 2 // površinski razmak između složenih segmenata

/** Lep korak ose (1, 2, 5, 10, …) tako da bude najviše ~5 podeoka. */
function korakOse(max: number) {
  for (const k of [1, 2, 5, 10, 20, 50, 100, 200, 500]) if (max / k <= 5) return k
  return 1000
}

/** Pravougaonik zaobljen samo na vrhu (kraj podatka), ravan na osnovici. */
function vrhZaobljen(x: number, y: number, s: number, v: number, r: number) {
  const rr = Math.min(r, v, s / 2)
  return `M${x},${y + v}V${y + rr}Q${x},${y} ${x + rr},${y}H${x + s - rr}Q${x + s},${y} ${x + s},${y + rr}V${y + v}Z`
}

/**
 * Složeni stubići po danu: aktivna (dole) + otkazana (gore).
 * Ručno u SVG-u – jedna vrsta grafikona ne opravdava biblioteku od 100 kB.
 */
export function Grafikon({ dani, novi }: { dani: Dan[]; novi: Set<string> }) {
  const okvir = useRef<HTMLDivElement>(null)
  const [sirina, setSirina] = useState(640)
  const [hover, setHover] = useState<number | null>(null)

  useLayoutEffect(() => {
    const el = okvir.current!
    const ro = new ResizeObserver(([e]) => setSirina(Math.max(280, e.contentRect.width)))
    ro.observe(el)
    return () => ro.disconnect()
  }, [])

  const max = Math.max(1, ...dani.map((d) => d.zakazano))
  const korak = korakOse(max)
  const vrhOse = Math.ceil(max / korak) * korak
  const unW = sirina - M.levo - M.desno
  const unH = VISINA - M.gore - M.dole
  const pojas = unW / dani.length
  const stub = Math.max(4, Math.min(pojas * 0.62, 32))
  const y = (v: number) => M.gore + unH - (v / vrhOse) * unH
  const svakiN = Math.ceil(dani.length / Math.max(1, Math.floor(unW / 46)))
  const vrhunac = dani.reduce((b, d, i) => (d.zakazano > dani[b].zakazano ? i : b), 0)

  const podeoci = Array.from({ length: vrhOse / korak + 1 }, (_, i) => i * korak)
  const h = hover !== null ? dani[hover] : null

  return (
    <div ref={okvir} className="relative">
      <svg width={sirina} height={VISINA} role="img"
        aria-label="Broj zakazanih custom paketa po danima, podeljen na aktivne i otkazane">
        {podeoci.map((p) => (
          <g key={p}>
            <line x1={M.levo} x2={sirina - M.desno} y1={y(p)} y2={y(p)}
              stroke="var(--color-line)" strokeWidth={p === 0 ? 1 : 0.5} strokeDasharray={p === 0 ? undefined : '2 4'} />
            <text x={M.levo - 8} y={y(p)} dy="0.32em" textAnchor="end" className="fill-muted text-[11px] tabular-nums">{p}</text>
          </g>
        ))}

        {dani.map((d, i) => {
          const x = M.levo + i * pojas + (pojas - stub) / 2
          const hA = (d.aktivno / vrhOse) * unH
          const hO = (d.otkazano / vrhOse) * unH
          const gapA = d.aktivno && d.otkazano ? RAZMAK : 0
          const aktivanVrh = d.otkazano === 0
          return (
            <g key={d.datum} className={novi.has(d.datum) ? 'stub-nov' : undefined}
              opacity={hover !== null && hover !== i ? 0.55 : 1}>
              {d.aktivno > 0 && (
                <path d={aktivanVrh ? vrhZaobljen(x, y(d.aktivno), stub, hA, 4)
                  : `M${x},${y(0)}V${y(d.aktivno) + gapA}H${x + stub}V${y(0)}Z`}
                  fill="var(--color-serija-aktivno)" />
              )}
              {d.otkazano > 0 && (
                <path d={vrhZaobljen(x, y(d.zakazano), stub, hO, 4)}
                  fill="var(--color-serija-otkazano)" />
              )}
              {i === vrhunac && d.zakazano > 0 && (
                <text x={x + stub / 2} y={y(d.zakazano) - 6} textAnchor="middle" className="fill-ink text-[12px] font-bold tabular-nums">
                  {d.zakazano}
                </text>
              )}
              {i % svakiN === 0 && (
                <text x={M.levo + i * pojas + pojas / 2} y={VISINA - 8} textAnchor="middle" className="fill-muted text-[11px] tabular-nums">
                  {kratko(d.datum)}
                </text>
              )}
              {/* Pogodak je cela kolona, ne samo obojeni deo – lakše se cilja i prazan dan */}
              <rect x={M.levo + i * pojas} y={M.gore} width={pojas} height={unH} fill="transparent"
                tabIndex={0} aria-label={`${dugo(d.datum)}: zakazano ${d.zakazano}, aktivno ${d.aktivno}, otkazano ${d.otkazano}`}
                onPointerEnter={() => setHover(i)} onPointerLeave={() => setHover(null)}
                onFocus={() => setHover(i)} onBlur={() => setHover(null)} className="outline-none" />
            </g>
          )
        })}
      </svg>

      {h && hover !== null && (
        <div role="tooltip"
          className="pointer-events-none absolute z-10 w-52 rounded-md border border-line bg-paper px-3 py-2 text-sm shadow-[0_6px_20px_-8px_rgb(20_42_51/0.35)]"
          style={{
            left: Math.min(Math.max(0, M.levo + hover * pojas + pojas / 2 - 104), sirina - 208),
            top: Math.max(0, y(h.zakazano) - 112),
          }}>
          <p className="font-bold first-letter:uppercase">{dugo(h.datum)}</p>
          <Red boja="var(--color-serija-aktivno)" vrednost={h.aktivno} naziv="aktivno" />
          <Red boja="var(--color-serija-otkazano)" vrednost={h.otkazano} naziv="otkazano" />
          <p className="mt-1 border-t border-line pt-1 text-muted">
            <b className="text-ink tabular-nums">{rsd(h.prihodRsd)}</b> prihod
          </p>
        </div>
      )}
    </div>
  )
}

function Red({ boja, vrednost, naziv }: { boja: string; vrednost: number; naziv: string }) {
  return (
    <p className="flex items-center gap-2">
      <span className="h-0.5 w-3 rounded" style={{ background: boja }} aria-hidden />
      <b className="w-6 tabular-nums">{vrednost}</b>
      <span className="text-muted">{naziv}</span>
    </p>
  )
}
