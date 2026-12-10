import { Link, Outlet, createFileRoute, redirect, useNavigate } from '@tanstack/react-router'
import { A2_URL, ApiGreska } from '../../api/klijent'
import { prijava } from '../../api/servisi'
import { sifarnici } from '../../admin/konfiguracija'

export const Route = createFileRoute('/admin')({
  // Čuvar rute: pre ulaska pitamo backend ko je prijavljen. Bez sesije → strana za prijavu.
  // Ovo je samo udobnost za korisnika; stvarnu zaštitu radi backend ([Authorize] → 401).
  beforeLoad: async ({ location }) => {
    try {
      return { korisnik: await prijava.ja() }
    } catch (e) {
      if (e instanceof ApiGreska && e.status === 401)
        throw redirect({ to: '/prijava', search: { nazad: location.href } })
      throw e
    }
  },
  component: AdminLayout,
})

function AdminLayout() {
  const { korisnik } = Route.useRouteContext()
  const navigate = useNavigate()
  const odjavi = async () => {
    await prijava.odjavi()
    navigate({ to: '/prijava', replace: true })
  }
  return (
    <div className="grid gap-8 md:grid-cols-[13rem_1fr]">
      <aside>
        <h1 className="text-2xl font-bold">Administracija</h1>
        <nav className="mt-4 flex flex-row flex-wrap gap-1 md:flex-col" aria-label="Šifarnici">
          {Object.entries(sifarnici).map(([kljuc, s]) => (
            <Link key={kljuc} to="/admin/$sifarnik" params={{ sifarnik: kljuc }}
              className="rounded-md px-3 py-2 text-muted hover:bg-paper hover:text-ink"
              activeProps={{ className: 'rounded-md px-3 py-2 bg-paper text-ink font-bold shadow-[inset_3px_0_0_var(--color-accent)]' }}>
              {s.naziv}
            </Link>
          ))}
        </nav>
        <a href={A2_URL}
          className="mt-6 block rounded-md px-3 py-2 text-muted hover:bg-paper hover:text-ink">
          Izveštaji
          <span className="block text-xs">Portal sa statistikom zakazivanja</span>
        </a>
        <div className="mt-6 border-t border-line pt-4 text-sm">
          <p className="text-muted">Prijavljeni ste kao <span className="font-bold text-ink">{korisnik.korisnickoIme}</span></p>
          <button type="button" onClick={odjavi} className="mt-1 text-muted underline underline-offset-2 hover:text-ink">
            Odjavi se
          </button>
        </div>
      </aside>
      <section><Outlet /></section>
    </div>
  )
}
