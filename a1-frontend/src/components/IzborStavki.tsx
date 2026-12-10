import { useEffect, useState } from 'react'
import { ponuda } from '../api/servisi'
import type { PonudaUsluge, TerminiLekara } from '../api/modeli'
import { danasPlus, datumDan, radniDanPosle, rsd, sat } from '../vreme'

/** Izabrana stavka paketa, sa podacima za prikaz (naziv, lekar, cena). */
export type Izabrana = {
  uslugaId: number; usluga: string; cenaRsd: number
  lekarId: number; lekar: string; pocetak: string; kraj: string
}

export const MIN_STAVKI = 2
export const MAX_STAVKI = 6
const RAZMAK_MS = 15 * 60_000

/** Da li se termin preklapa sa nekom od već izabranih stavki (uz obavezni razmak od 15 min). */
const kolidira = (t: { pocetak: string; kraj: string }, izabrane: Izabrana[]) =>
  izabrane.some((s) =>
    Date.parse(t.pocetak) < Date.parse(s.kraj) + RAZMAK_MS && Date.parse(s.pocetak) < Date.parse(t.kraj) + RAZMAK_MS)

/**
 * Izbor usluga i termina. Koristi se i za novo zakazivanje i za izmenu postojećeg.
 * Prikazuje samo slobodne termine koji ne kolidiraju sa onim što je pacijent već izabrao –
 * konačnu proveru (zauzetost kod lekara, rokovi) svejedno radi backend.
 */
export function IzborStavki({ usluge, izabrane, promeni, pocetniDatum }: {
  usluge: PonudaUsluge[]
  izabrane: Izabrana[]
  promeni: (s: Izabrana[]) => void
  pocetniDatum?: string
}) {
  const [datum, setDatum] = useState(pocetniDatum ?? radniDanPosle(2))
  const [uslugaId, setUslugaId] = useState<number | null>(null)

  const preostale = usluge.filter((u) => !izabrane.some((s) => s.uslugaId === u.id))
  const pun = izabrane.length >= MAX_STAVKI

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-end gap-4">
        <label className="block">
          <span className="mb-1 block font-bold">Dan dolaska</span>
          <input type="date" value={datum} min={danasPlus(1)} max={danasPlus(60)}
            onChange={(e) => setDatum(e.target.value)}
            className="rounded-md border border-line bg-paper px-3 py-2" />
        </label>
        <p className="pb-2 text-sm text-muted">Termini su mogući od 24 sata do 60 dana unapred.</p>
      </div>

      {pun ? (
        <p className="text-muted">Paket ima najviše {MAX_STAVKI} usluga. Uklonite neku da biste dodali drugu.</p>
      ) : (
        <fieldset>
          <legend className="mb-2 font-bold">
            {izabrane.length === 0 ? 'Izaberite prvu uslugu' : 'Dodajte još jednu uslugu'}
          </legend>
          {/* Mreža pločica razdvojenih tankim linijama (gap-px na obojenoj podlozi) */}
          <div className="grid grid-cols-1 gap-px overflow-hidden rounded-xl border border-line bg-line sm:grid-cols-2 xl:grid-cols-3">
            {preostale.map((u) => (
              <button key={u.id} type="button" aria-pressed={uslugaId === u.id}
                onClick={() => setUslugaId(uslugaId === u.id ? null : u.id)}
                className={`flex items-baseline justify-between gap-3 px-4 py-3.5 text-left ${uslugaId === u.id
                  ? 'bg-accent-soft text-ink' : 'bg-mist hover:bg-paper'}`}>
                <span>
                  <span className={`block font-bold ${uslugaId === u.id ? 'text-accent' : ''}`}>{u.naziv}</span>
                  <span className="text-sm text-muted">{u.trajanjeMin} min</span>
                </span>
                <span className="shrink-0 text-sm tabular-nums">{rsd(u.cenaRsd)}</span>
              </button>
            ))}
          </div>
        </fieldset>
      )}

      {uslugaId !== null && !pun && (
        <SlobodniTermini key={`${uslugaId}-${datum}`} usluga={usluge.find((u) => u.id === uslugaId)!}
          datum={datum} izabrane={izabrane}
          izaberi={(s) => { promeni([...izabrane, s]); setUslugaId(null) }} />
      )}
    </div>
  )
}

function SlobodniTermini({ usluga, datum, izabrane, izaberi }: {
  usluga: PonudaUsluge; datum: string; izabrane: Izabrana[]; izaberi: (s: Izabrana) => void
}) {
  const [lekari, setLekari] = useState<TerminiLekara[] | null>(null)
  const [greska, setGreska] = useState<string | null>(null)
  const [lekarId, setLekarId] = useState<number | null>(null)

  useEffect(() => {
    ponuda.termini(usluga.id, datum)
      .then((l) => { setLekari(l); setLekarId(l[0]?.lekarId ?? null) })
      .catch((e: Error) => setGreska(e.message))
  }, [usluga.id, datum])

  if (greska) return <p role="alert" className="text-danger">{greska}</p>
  if (!lekari) return <p className="text-muted">Tražim slobodne termine…</p>
  if (lekari.length === 0)
    return <p className="text-muted">Za uslugu „{usluga.naziv}“ nema slobodnih termina {datumDan(datum + 'T12:00:00Z')}. Probajte drugi dan.</p>

  const lekar = lekari.find((l) => l.lekarId === lekarId) ?? lekari[0]
  const termini = lekar.termini.filter((t) => !kolidira(t, izabrane))

  return (
    <div className="rounded-xl border border-line bg-paper p-5">
      <p className="font-bold">{usluga.naziv}: izaberite lekara i vreme</p>
      {lekari.length > 1 && (
        <div className="mt-3 flex flex-wrap gap-2" role="radiogroup" aria-label="Lekar">
          {lekari.map((l) => (
            <button key={l.lekarId} type="button" role="radio" aria-checked={l.lekarId === lekar.lekarId}
              onClick={() => setLekarId(l.lekarId)}
              className={`rounded-full border px-3 py-1 text-sm ${l.lekarId === lekar.lekarId
                ? 'border-ink bg-ink text-mist' : 'border-line text-muted hover:text-ink'}`}>
              {l.lekar}
            </button>
          ))}
        </div>
      )}
      {termini.length === 0 ? (
        <p className="mt-3 text-muted">Kod ovog lekara nema termina koji se uklapaju sa ostatkom paketa.</p>
      ) : (
        <div className="mt-3 grid grid-cols-[repeat(auto-fill,minmax(4.5rem,1fr))] gap-1.5">
          {termini.map((t) => (
            <button key={t.pocetak} type="button"
              onClick={() => izaberi({
                uslugaId: usluga.id, usluga: usluga.naziv, cenaRsd: usluga.cenaRsd,
                lekarId: lekar.lekarId, lekar: lekar.lekar, pocetak: t.pocetak, kraj: t.kraj,
              })}
              className="rounded-full border border-line-strong py-1.5 tabular-nums hover:border-accent hover:bg-accent-soft hover:text-accent">
              {sat(t.pocetak)}
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
