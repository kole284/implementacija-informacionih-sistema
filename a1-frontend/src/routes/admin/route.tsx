import { Link, Outlet, createFileRoute } from '@tanstack/react-router'
import { sifarnici } from '../../admin/konfiguracija'

export const Route = createFileRoute('/admin')({ component: AdminLayout })

function AdminLayout() {
  return (
    <div className="grid gap-8 md:grid-cols-[13rem_1fr]">
      <aside>
        <h1 className="text-2xl font-bold">Administracija</h1>
        <nav className="mt-4 flex flex-row flex-wrap gap-1 md:flex-col" aria-label="Šifarnici">
          {Object.entries(sifarnici).map(([kljuc, s]) => (
            <Link key={kljuc} to="/admin/$sifarnik" params={{ sifarnik: kljuc }}
              className="rounded-md px-3 py-2 text-muted hover:bg-paper hover:text-ink"
              activeProps={{ className: 'rounded-md px-3 py-2 bg-paper text-ink font-bold shadow-[inset_3px_0_0_var(--color-lagoon)]' }}>
              {s.naziv}
            </Link>
          ))}
        </nav>
      </aside>
      <section><Outlet /></section>
    </div>
  )
}
