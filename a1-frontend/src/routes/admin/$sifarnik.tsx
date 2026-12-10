import { useEffect, useRef, useState } from 'react'
import { createFileRoute, notFound, useRouter } from '@tanstack/react-router'
import { ApiGreska } from '../../api/klijent'
import type { StatusSifarnika, UslugaDto } from '../../api/modeli'
import { ceneOpcije, sifarnici, type Forma, type Polje } from '../../admin/konfiguracija'
import { Status } from '../../components/Status'

type Filter = StatusSifarnika | 'sve'

export const Route = createFileRoute('/admin/$sifarnik')({
  validateSearch: (s: Record<string, unknown>): { status?: StatusSifarnika } =>
    ['UObradi', 'Aktivan', 'Pasivan'].includes(s.status as string) ? { status: s.status as StatusSifarnika } : {},
  loaderDeps: ({ search }) => ({ status: search.status }),
  loader: async ({ params, deps }) => {
    const s = sifarnici[params.sifarnik]
    if (!s) throw notFound()
    return s.api.sve(deps.status)
  },
  component: SifarnikStrana,
})

const filteri: { v: Filter; tekst: string }[] = [
  { v: 'sve', tekst: 'Svi' }, { v: 'UObradi', tekst: 'U obradi' }, { v: 'Aktivan', tekst: 'Aktivni' }, { v: 'Pasivan', tekst: 'Pasivni' },
]

/** Otvoren panel: null = zatvoren, 'novi' = kreiranje, inače objekat koji se menja. */
type Izbor = null | 'novi' | { id: number; status: StatusSifarnika }

function SifarnikStrana() {
  const { sifarnik: kljuc } = Route.useParams()
  const { status } = Route.useSearch()
  const stavke = Route.useLoaderData() as ({ id: number; status: StatusSifarnika } & Record<string, unknown>)[]
  const navigate = Route.useNavigate()
  const router = useRouter()
  const s = sifarnici[kljuc]
  const [izbor, setIzbor] = useState<Izbor>(null)

  useEffect(() => setIzbor(null), [kljuc])

  const izabran = izbor && izbor !== 'novi' ? stavke.find((x) => x.id === izbor.id) : undefined

  return (
    <>
      <div className="flex flex-wrap items-end justify-between gap-3">
        <h2 className="text-3xl font-bold">{s.naziv}</h2>
        <button onClick={() => setIzbor('novi')}
          className="rounded-md bg-accent-fill px-4 py-2 font-bold text-white hover:bg-accent-press">
          Dodaj {s.jednina}
        </button>
      </div>

      <div role="tablist" className="mt-5 flex gap-1 border-b border-line">
        {filteri.map((f) => {
          const aktivan = (status ?? 'sve') === f.v
          return (
            <button key={f.v} role="tab" aria-selected={aktivan}
              onClick={() => navigate({ search: f.v === 'sve' ? {} : { status: f.v } })}
              className={`-mb-px border-b-2 px-3 py-2 ${aktivan ? 'border-accent font-bold text-ink' : 'border-transparent text-muted hover:text-ink'}`}>
              {f.tekst}
            </button>
          )
        })}
      </div>

      <div className={`mt-4 grid gap-6 ${izbor ? 'lg:grid-cols-[1fr_24rem]' : ''}`}>
        <div className="overflow-x-auto">
          {stavke.length === 0 ? (
            <p className="py-10 text-muted">Nema zapisa u ovom statusu.</p>
          ) : (
            <table className="w-full border-collapse bg-paper text-left">
              <thead>
                <tr className="border-b border-line text-sm text-muted">
                  {s.kolone.map((k) => (
                    <th key={k.naslov} className={`px-4 py-2 font-normal ${k.desno ? 'text-right' : ''}`}>{k.naslov}</th>
                  ))}
                  <th className="px-4 py-2 font-normal">Status</th>
                </tr>
              </thead>
              <tbody>
                {stavke.map((x) => {
                  const otvoren = izbor !== null && izbor !== 'novi' && izbor.id === x.id
                  return (
                    <tr key={x.id} onClick={() => setIzbor(x)}
                      className={`cursor-pointer border-b border-line last:border-0 ${otvoren ? 'bg-accent-soft/60' : 'hover:bg-mist'}`}>
                      {s.kolone.map((k, i) => (
                        <td key={k.naslov} className={`px-4 py-2.5 ${k.desno ? 'text-right tabular-nums' : ''}`}>
                          {i === 0 ? (
                            <button className="text-left font-bold" onClick={(e) => { e.stopPropagation(); setIzbor(x) }}>
                              {k.prikaz(x)}
                            </button>
                          ) : k.prikaz(x)}
                        </td>
                      ))}
                      <td className="px-4 py-2.5"><Status status={x.status} /></td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          )}
        </div>

        {izbor && (
          <Panel key={izbor === 'novi' ? 'novi' : izbor.id}
            kljuc={kljuc} objekat={izabran}
            zatvori={() => setIzbor(null)}
            sacuvano={async (dto) => { await router.invalidate(); setIzbor(dto) }} />
        )}
      </div>
    </>
  )
}

function Panel({ kljuc, objekat, zatvori, sacuvano }: {
  kljuc: string
  objekat?: { id: number; status: StatusSifarnika }
  zatvori: () => void
  sacuvano: (dto: { id: number; status: StatusSifarnika }) => Promise<void>
}) {
  const s = sifarnici[kljuc]
  const [forma, setForma] = useState<Forma>(() => (objekat ? s.uFormu(objekat) : {}))
  const [greska, setGreska] = useState<ApiGreska | null>(null)
  const [poruka, setPoruka] = useState<string | null>(null)
  const [radi, setRadi] = useState(false)
  const ref = useRef<HTMLElement>(null)
  // Na uskom ekranu panel je ispod tabele – dovedi ga u vidno polje
  useEffect(() => { ref.current?.scrollIntoView({ block: 'nearest', behavior: 'smooth' }) }, [])

  const izvrsi = async (akcija: () => Promise<{ id: number; status: StatusSifarnika }>, uspeh: string) => {
    setRadi(true); setGreska(null); setPoruka(null)
    try {
      const dto = await akcija()
      await sacuvano(dto)
      setPoruka(uspeh)
    } catch (e) {
      setGreska(e instanceof ApiGreska ? e : new ApiGreska(0, 'Server nije dostupan.'))
    } finally {
      setRadi(false)
    }
  }

  const sacuvaj = (e: React.FormEvent) => {
    e.preventDefault()
    const telo = s.uZahtev(forma)
    izvrsi(() => (objekat ? s.api.izmeni(objekat.id, telo) : s.api.kreiraj(telo)), objekat ? 'Izmene su sačuvane.' : 'Zapis je dodat u statusu „U obradi“.')
  }

  // Greške validacije stižu po nazivu svojstva (npr. „TrajanjeMin“ ili „Stavke[0].CenaRsd“)
  const greskaPolja = (k: string) =>
    Object.entries(greska?.polja ?? {}).filter(([p]) => p.split(/[.[]/)[0].toLowerCase() === k.toLowerCase()).flatMap(([, v]) => v)[0]

  return (
    <aside ref={ref} className="self-start border border-line bg-paper p-5" aria-label="Detalji">
      <div className="flex items-start justify-between gap-3">
        <h3 className="text-xl font-bold">{objekat ? s.naslovStavke(objekat) : `Nov zapis: ${s.jednina}`}</h3>
        <button onClick={zatvori} className="text-muted hover:text-ink" aria-label="Zatvori">✕</button>
      </div>
      {objekat && <div className="mt-2"><Status status={objekat.status} /></div>}

      <form onSubmit={sacuvaj} className="mt-4 space-y-4" noValidate>
        {s.polja.map((p) => (
          <PoljeForme key={p.kljuc} polje={p} vrednost={forma[p.kljuc]} greska={greskaPolja(p.kljuc)}
            promeni={(v) => setForma((f) => ({ ...f, [p.kljuc]: v }))} />
        ))}

        {greska && <p role="alert" className="rounded-md border border-danger/30 bg-danger/5 px-3 py-2 text-danger">{greska.message}</p>}
        {poruka && <p role="status" className="rounded-md border border-ok/30 bg-ok-soft px-3 py-2 text-ok">{poruka}</p>}

        <div className="flex flex-wrap gap-2 pt-1">
          <button disabled={radi} className="rounded-md bg-accent-fill px-4 py-2 font-bold text-white hover:bg-accent-press disabled:opacity-50">
            {objekat ? 'Sačuvaj izmene' : 'Dodaj'}
          </button>
          {objekat && objekat.status !== 'Aktivan' && (
            <button type="button" disabled={radi} onClick={() => izvrsi(() => s.api.aktiviraj(objekat.id), 'Zapis je aktiviran.')}
              className="rounded-md border border-accent px-4 py-2 font-bold text-accent hover:bg-accent-soft disabled:opacity-50">
              Aktiviraj
            </button>
          )}
          {objekat?.status === 'Aktivan' && (
            <button type="button" disabled={radi} onClick={() => izvrsi(() => s.api.pasiviraj(objekat.id), 'Zapis je pasiviziran.')}
              className="rounded-md border border-line px-4 py-2 text-muted hover:border-ink hover:text-ink disabled:opacity-50">
              Pasiviziraj
            </button>
          )}
        </div>
      </form>
    </aside>
  )
}

const ulaz = 'w-full rounded-md border border-line bg-paper px-3 py-2 aria-[invalid=true]:border-danger'

function PoljeForme({ polje, vrednost, greska, promeni }: {
  polje: Polje; vrednost: unknown; greska?: string; promeni: (v: unknown) => void
}) {
  const id = `polje-${polje.kljuc}`
  const [opcije, setOpcije] = useState<{ id: number; naziv: string }[]>([])
  const [usluge, setUsluge] = useState<UslugaDto[]>([])

  useEffect(() => {
    if (polje.tip === 'izbor' || polje.tip === 'viseIzbora') polje.opcije().then(setOpcije)
    if (polje.tip === 'cene') ceneOpcije().then(setUsluge)
  }, [polje])

  const opis = greska ? <p className="mt-1 text-sm text-danger">{greska}</p>
    : 'pomoc' in polje && polje.pomoc ? <p className="mt-1 text-sm text-muted">{polje.pomoc}</p> : null

  if (polje.tip === 'viseIzbora' || polje.tip === 'cene') {
    return (
      <fieldset>
        <legend className="mb-1 font-bold">{polje.naziv}</legend>
        {polje.tip === 'viseIzbora' ? (
          <div className="flex flex-wrap gap-2">
            {opcije.map((o) => {
              const izabrani = (vrednost as number[] | undefined) ?? []
              const ukljucen = izabrani.includes(o.id)
              return (
                <label key={o.id} className={`cursor-pointer rounded-full border px-3 py-1 text-sm ${ukljucen ? 'border-accent bg-accent-soft text-accent' : 'border-line text-muted'}`}>
                  <input type="checkbox" className="sr-only" checked={ukljucen}
                    onChange={() => promeni(ukljucen ? izabrani.filter((x) => x !== o.id) : [...izabrani, o.id])} />
                  {o.naziv}
                </label>
              )
            })}
          </div>
        ) : (
          <div className="divide-y divide-line border-y border-line">
            {usluge.map((u) => {
              const cene = (vrednost as Record<string, string> | undefined) ?? {}
              return (
                <label key={u.id} className="flex items-center gap-3 py-1.5">
                  <span className="flex-1 text-sm">{u.naziv}</span>
                  <input inputMode="decimal" className={`${ulaz} w-28 text-right`} placeholder="—"
                    value={cene[u.id] ?? ''} onChange={(e) => promeni({ ...cene, [u.id]: e.target.value })} />
                </label>
              )
            })}
          </div>
        )}
        {opis}
      </fieldset>
    )
  }

  const zajednicko = {
    id, 'aria-invalid': !!greska, className: ulaz,
    value: (vrednost as string | number | undefined) ?? '',
    onChange: (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => promeni(e.target.value),
  }

  return (
    <div>
      <label htmlFor={id} className="mb-1 block font-bold">
        {polje.naziv}{'obavezno' in polje && polje.obavezno && <span className="text-danger" aria-hidden> *</span>}
      </label>
      {polje.tip === 'dugTekst' ? <textarea rows={3} {...zajednicko} />
        : polje.tip === 'izbor' ? (
          <select {...zajednicko}>
            <option value="">Izaberite…</option>
            {opcije.map((o) => <option key={o.id} value={o.id}>{o.naziv}</option>)}
          </select>
        )
        : <input type={{ tekst: 'text', broj: 'number', datum: 'date', vreme: 'time' }[polje.tip]} step={polje.tip === 'vreme' ? 900 : undefined} {...zajednicko} />}
      {opis}
    </div>
  )
}
