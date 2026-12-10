import { useLayoutEffect, useRef, useState } from 'react'
import type { Dan } from './api'
import { dugo, kratko, rsd } from './vreme'

const VISINA = 280
const M = { gore: 22, levo: 34, desno: 12, dole: 28 }

const SERIJE = [
  { kljuc: 'aktivno', naziv: 'aktivno', boja: 'var(--color-serija-aktivno)' },
  { kljuc: 'otkazano', naziv: 'otkazano', boja: 'var(--color-serija-otkazano)' },
] as const

/** Lep korak ose (1, 2, 5, 10, …) tako da bude najviše ~5 podeoka. */
function korakOse(max: number) {
  for (const k of [1, 2, 5, 10, 20, 50, 100, 200, 500]) if (max / k <= 5) return k
  return 1000
}

/**
 * Linijski grafikon po danu: jedna linija za aktivna, jedna za otkazana zakazivanja.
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

  const max = Math.max(1, ...dani.flatMap((d) => [d.aktivno, d.otkazano]))
  const korak = korakOse(max)
  const vrhOse = Math.ceil(max / korak) * korak
  const unW = sirina - M.levo - M.desno
  const unH = VISINA - M.gore - M.dole
  const pojas = unW / dani.length
  const x = (i: number) => M.levo + i * pojas + pojas / 2
  const y = (v: number) => M.gore + unH - (v / vrhOse) * unH
  const svakiN = Math.ceil(dani.length / Math.max(1, Math.floor(unW / 46)))
  const tacke = pojas >= 10 // pri gustim danima same linije su čitljivije od tačaka

  // Vrh aktivnih – jedina vrednost ispisana direktno na grafikonu
  const vrhunac = dani.reduce((b, d, i) => (d.aktivno > dani[b].aktivno ? i : b), 0)

  const podeoci = Array.from({ length: vrhOse / korak + 1 }, (_, i) => i * korak)
  const h = hover !== null ? dani[hover] : null

  return (
    <div ref={okvir} className="relative">
      <svg width={sirina} height={VISINA} role="img"
        aria-label="Linijski grafikon: broj aktivnih i otkazanih custom paketa po danima">
        {podeoci.map((p) => (
          <g key={p}>
            <line x1={M.levo} x2={sirina - M.desno} y1={y(p)} y2={y(p)}
              stroke="var(--color-line)" strokeWidth={p === 0 ? 1 : 0.5} strokeDasharray={p === 0 ? undefined : '2 4'} />
            <text x={M.levo - 8} y={y(p)} dy="0.32em" textAnchor="end" className="fill-muted text-[11px] tabular-nums">{p}</text>
          </g>
        ))}

        {dani.map((d, i) => i % svakiN === 0 && (
          <text key={d.datum} x={x(i)} y={VISINA - 8} textAnchor="middle" className="fill-muted text-[11px] tabular-nums">
            {kratko(d.datum)}
          </text>
        ))}

        {hover !== null && (
          <line x1={x(hover)} x2={x(hover)} y1={M.gore} y2={M.gore + unH} stroke="var(--color-line)" strokeWidth={1} />
        )}

        {SERIJE.map((s) => (
          <g key={s.kljuc}>
            <polyline points={dani.map((d, i) => `${x(i)},${y(d[s.kljuc])}`).join(' ')}
              fill="none" stroke={s.boja} strokeWidth={2} strokeLinejoin="round" strokeLinecap="round" />
            {dani.map((d, i) => {
              const istaknut = hover === i
              if (!tacke && !istaknut && !novi.has(d.datum)) return null
              return (
                <circle key={d.datum} cx={x(i)} cy={y(d[s.kljuc])} r={istaknut ? 4.5 : 3}
                  fill={istaknut ? s.boja : 'var(--color-paper)'} stroke={s.boja} strokeWidth={2}
                  className={novi.has(d.datum) ? 'dan-nov' : undefined} />
              )
            })}
          </g>
        ))}

        {dani[vrhunac].aktivno > 0 && (
          <text x={x(vrhunac)} y={y(dani[vrhunac].aktivno) - 9} textAnchor="middle" className="fill-ink text-[12px] font-bold tabular-nums">
            {dani[vrhunac].aktivno}
          </text>
        )}

        {/* Pogodak je cela kolona dana, ne tačka – lakše se cilja i prazan dan */}
        {dani.map((d, i) => (
          <rect key={d.datum} x={M.levo + i * pojas} y={M.gore} width={pojas} height={unH} fill="transparent"
            tabIndex={0} aria-label={`${dugo(d.datum)}: aktivno ${d.aktivno}, otkazano ${d.otkazano}`}
            onPointerEnter={() => setHover(i)} onPointerLeave={() => setHover(null)}
            onFocus={() => setHover(i)} onBlur={() => setHover(null)} className="outline-none" />
        ))}
      </svg>

      {h && hover !== null && (
        <div role="tooltip"
          className="pointer-events-none absolute z-10 w-52 rounded-md border border-line bg-paper px-3 py-2 text-sm shadow-[0_6px_20px_-8px_rgb(20_42_51/0.35)]"
          style={{
            left: Math.min(Math.max(0, x(hover) - 104), sirina - 208),
            top: Math.max(0, y(Math.max(h.aktivno, h.otkazano)) - 112),
          }}>
          <p className="font-bold first-letter:uppercase">{dugo(h.datum)}</p>
          {SERIJE.map((s) => <Red key={s.kljuc} boja={s.boja} vrednost={h[s.kljuc]} naziv={s.naziv} />)}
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
