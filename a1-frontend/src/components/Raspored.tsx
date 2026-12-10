import { datumDan, lokalniDan, rsd, sat } from '../vreme'

type Stavka = { uslugaId: number; usluga: string; lekar: string; pocetak: string; kraj: string; cenaRsd: number }

/**
 * „Vaš dan“: paket prikazan kao vremenska traka dolaska – usluge po redu,
 * sa pauzama između njih. Ovo je centralni element obe stranice za pacijenta.
 */
export function Raspored({ stavke, ukloni, prazno }: {
  stavke: Stavka[]
  ukloni?: (uslugaId: number) => void
  prazno?: string
}) {
  if (stavke.length === 0)
    return <p className="py-6 text-muted">{prazno ?? 'Još niste izabrali nijednu uslugu.'}</p>

  const poRedu = [...stavke].sort((a, b) => Date.parse(a.pocetak) - Date.parse(b.pocetak))
  const dani = [...new Set(poRedu.map((s) => lokalniDan(s.pocetak)))]

  return (
    <div className="space-y-5">
      {dani.map((dan) => {
        const tog = poRedu.filter((s) => lokalniDan(s.pocetak) === dan)
        return (
          <div key={dan}>
            <p className="font-display text-lg font-bold first-letter:uppercase">{datumDan(tog[0].pocetak)}</p>
            <ol className="mt-2">
              {tog.map((s, i) => {
                const pauza = i > 0 ? Math.round((Date.parse(s.pocetak) - Date.parse(tog[i - 1].kraj)) / 60_000) : null
                return (
                  <li key={s.uslugaId}>
                    {pauza !== null && (
                      <p className="ml-[4.25rem] border-l-2 border-dashed border-line py-1.5 pl-4 text-sm text-muted">
                        pauza {pauza >= 60 ? `${Math.floor(pauza / 60)} h ${pauza % 60 ? `${pauza % 60} min` : ''}` : `${pauza} min`}
                      </p>
                    )}
                    <div className="grid grid-cols-[3.5rem_1fr_auto] items-start gap-x-3">
                      <span className="pt-0.5 text-right font-display text-lg font-bold tabular-nums">{sat(s.pocetak)}</span>
                      <div className="border-l-4 border-accent pl-3">
                        <p className="font-bold leading-snug">{s.usluga}</p>
                        <p className="text-sm text-muted">{s.lekar} · do {sat(s.kraj)}</p>
                      </div>
                      <div className="text-right">
                        <p className="tabular-nums">{rsd(s.cenaRsd)}</p>
                        {ukloni && (
                          <button type="button" onClick={() => ukloni(s.uslugaId)}
                            className="text-sm text-muted underline hover:text-danger">
                            Ukloni
                          </button>
                        )}
                      </div>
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
