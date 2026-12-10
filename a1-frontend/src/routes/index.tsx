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
      <section className="max-w-2xl">
        <h1 className="text-4xl font-bold sm:text-5xl">Složite svoj paket pregleda</h1>
        <p className="mt-3 text-lg text-muted">
          Izaberite od 2 do 6 usluga, kod lekara i u terminima koji vam odgovaraju. Sve obavljate u jednom dolasku,
          a za sledeće zakazivanje dobijate promo-kod.
        </p>
        <Link to="/zakazivanje"
          className="mt-6 inline-block rounded-md bg-lagoon px-5 py-3 font-bold text-white hover:bg-ink">
          Zakaži paket
        </Link>
      </section>

      <h2 className="mt-12 text-2xl font-bold">Usluge i cene</h2>
      <ul className="mt-4 divide-y divide-line border-y border-line bg-paper">
        {usluge.map((u) => (
          <li key={u.id} className="flex items-baseline gap-4 px-4 py-3">
            <div className="flex-1">
              <p className="font-bold">{u.naziv}</p>
              {u.opis && <p className="text-sm text-muted">{u.opis}</p>}
            </div>
            <span className="text-sm text-muted">{u.trajanjeMin} min</span>
            <span className="w-28 text-right font-bold tabular-nums">{rsd.format(u.cenaRsd)} RSD</span>
          </li>
        ))}
      </ul>
    </>
  )
}
