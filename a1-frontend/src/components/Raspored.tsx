import { datumDan, lokalniDan, rsd, sat } from '../vreme'

type Stavka = { uslugaId: number; usluga: string; lekar: string; pocetak: string; kraj: string; cenaRsd: number }

const trajanje = (min: number) =>
  min >= 60 ? `${Math.floor(min / 60)} h${min % 60 ? ` ${min % 60} min` : ''}` : `${min} min`

/**
 * „Vaš dan“: paket kao vertikalna vremenska osa dolaska. Svaki termin je crvena tačka na osi,
 * a deo ose do sledeće tačke nosi pauzu između termina. Koristi se u čarobnjaku i na „Moje zakazivanje“.
 */
export function Raspored({ stavke, ukloni, prazno }: {
  stavke: Stavka[]
  ukloni?: (uslugaId: number) => void
  prazno?: string
}) {
  if (stavke.length === 0)
    return <p className="py-4 text-muted">{prazno ?? 'Još niste izabrali nijednu uslugu.'}</p>

  const poRedu = [...stavke].sort((a, b) => Date.parse(a.pocetak) - Date.parse(b.pocetak))
  const dani = [...new Set(poRedu.map((s) => lokalniDan(s.pocetak)))]

  return (
    <div className="space-y-6">
      {dani.map((dan) => {
        const tog = poRedu.filter((s) => lokalniDan(s.pocetak) === dan)
        return (
          <div key={dan}>
            <p className="font-display text-lg first-letter:uppercase [font-stretch:85%]">{datumDan(tog[0].pocetak)}</p>
            <ol className="mt-3">
              {tog.map((s, i) => {
                const sledeca = tog[i + 1]
                const pauza = sledeca ? Math.round((Date.parse(sledeca.pocetak) - Date.parse(s.kraj)) / 60_000) : null
                return (
                  <li key={s.uslugaId} className="grid grid-cols-[3.25rem_1rem_1fr_auto] gap-x-3">
                    <span className="pt-px text-right font-display text-lg leading-6 tabular-nums">{sat(s.pocetak)}</span>
                    {/* Osa: tačka termina i linija do sledećeg */}
                    <span className="relative flex justify-center" aria-hidden>
                      <span className="relative z-10 mt-1.5 size-3 rounded-full border-2 border-accent bg-mist" />
                      {sledeca && <span className="absolute top-5 -bottom-1.5 w-px bg-line-strong" />}
                    </span>
                    <div className={sledeca ? 'pb-2' : ''}>
                      <p className="leading-6 font-bold">{s.usluga}</p>
                      <p className="text-sm text-muted">{s.lekar} · do {sat(s.kraj)}</p>
                      {pauza !== null && (
                        <p className="py-3 text-sm text-muted">pauza {trajanje(pauza)}</p>
                      )}
                    </div>
                    <div className="text-right">
                      <p className="leading-6 tabular-nums">{rsd(s.cenaRsd)}</p>
                      {ukloni && (
                        <button type="button" onClick={() => ukloni(s.uslugaId)}
                          className="text-sm text-muted underline underline-offset-2 hover:text-danger">
                          Ukloni
                        </button>
                      )}
                    </div>
                  </li>
                )
              })}
            </ol>
          </div>
        )
      })}
    </div>
  )
}
