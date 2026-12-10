import { Link, Outlet, createRootRoute } from '@tanstack/react-router'

export const Route = createRootRoute({ component: Koren })

const nav = 'rounded-md px-3 py-2 text-muted hover:text-ink'
const aktivan = { className: 'rounded-md px-3 py-2 bg-lagoon-soft text-lagoon font-bold' }

function Koren() {
  return (
    <>
      <header className="border-b border-line bg-paper">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-6 gap-y-2 px-5 py-3">
          <Link to="/" className="font-display text-xl font-bold text-ink">Klinika Vračar</Link>
          <nav className="flex flex-wrap gap-1 text-[0.95rem]">
            <Link to="/" className={nav} activeProps={aktivan} activeOptions={{ exact: true }}>Usluge</Link>
            <Link to="/zakazivanje" className={nav} activeProps={aktivan}>Zakaži paket</Link>
            <Link to="/moje-zakazivanje" className={nav} activeProps={aktivan}>Moje zakazivanje</Link>
            <Link to="/admin" className={nav} activeProps={aktivan}>Administracija</Link>
          </nav>
        </div>
      </header>
      <main className="mx-auto max-w-6xl px-5 py-8">
        <Outlet />
      </main>
    </>
  )
}
