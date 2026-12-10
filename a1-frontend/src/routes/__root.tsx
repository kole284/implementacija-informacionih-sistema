import { Link, Outlet, createRootRoute } from '@tanstack/react-router'

export const Route = createRootRoute({ component: Koren })

// Aktivna stavka se označava tankom crvenom linijom ispod, ne obojenom pilulom
const nav = 'border-b-2 border-transparent px-1 py-2 text-muted hover:text-ink'
const aktivan = { className: 'border-b-2 border-accent px-1 py-2 text-ink font-bold' }

function Koren() {
  return (
    <>
      <header className="border-b border-line">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-8 gap-y-2 px-5 py-4">
          <Link to="/" className="flex items-center gap-2 font-display text-xl font-semibold tracking-tight text-ink [font-stretch:80%]">
            <Otkucaj />
            Klinika Vračar
          </Link>
          {/* Na telefonu: logo i dugme u prvom redu, meni u drugom; na širem ekranu sve u jednom redu */}
          <Link to="/zakazivanje"
            className="order-2 ml-auto rounded-full bg-accent-fill px-4 py-2 font-bold text-white hover:bg-accent-press sm:order-3"
            activeProps={{ className: 'order-2 ml-auto rounded-full bg-accent-press px-4 py-2 font-bold text-white sm:order-3' }}>
            Zakaži paket
          </Link>
          <nav className="order-3 flex w-full items-center gap-x-5 text-[0.95rem] whitespace-nowrap sm:order-2 sm:w-auto sm:gap-x-6">
            <Link to="/" className={nav} activeProps={aktivan} activeOptions={{ exact: true }}>Usluge</Link>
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

/** Znak klinike: jedan otkucaj, isti motiv kao linija pulsa na početnoj. */
function Otkucaj() {
  return (
    <svg width="22" height="16" viewBox="0 0 22 16" aria-hidden className="text-accent">
      <path d="M1 10h5l2-6 3 10 2.5-7 1.5 3H21" fill="none" stroke="currentColor" strokeWidth="2"
        strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  )
}
