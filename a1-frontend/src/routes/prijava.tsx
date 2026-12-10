import { useState } from 'react'
import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { ApiGreska } from '../api/klijent'
import { prijava } from '../api/servisi'

type Pretraga = { nazad?: string }

export const Route = createFileRoute('/prijava')({
  validateSearch: (s: Record<string, unknown>): Pretraga => ({
    // Vraćamo korisnika samo unutar administracije – nikad na proizvoljnu adresu iz linka (open redirect)
    nazad: typeof s.nazad === 'string' && s.nazad.startsWith('/admin') ? s.nazad : undefined,
  }),
  component: Prijava,
})

function Prijava() {
  const { nazad } = Route.useSearch()
  const navigate = useNavigate()
  const [ime, setIme] = useState('')
  const [lozinka, setLozinka] = useState('')
  const [greska, setGreska] = useState<string | null>(null)
  const [salje, setSalje] = useState(false)

  const posalji = async (e: React.FormEvent) => {
    e.preventDefault()
    setSalje(true); setGreska(null)
    try {
      await prijava.prijavi(ime.trim(), lozinka)
      navigate({ to: nazad ?? '/admin', replace: true })
    } catch (e) {
      setGreska(e instanceof ApiGreska
        ? e.status === 429 ? 'Previše pokušaja. Sačekajte minut pa pokušajte ponovo.' : e.message
        : 'Server nije dostupan.')
      setLozinka('')
    } finally {
      setSalje(false)
    }
  }

  return (
    <div className="mx-auto max-w-sm pt-6 sm:pt-12">
      <h1 className="text-[clamp(2.75rem,6vw,4rem)] leading-[0.95] font-light tracking-[-0.02em] [font-stretch:75%]">
        Prijava za osoblje
      </h1>
      <p className="mt-3 text-muted">Administracija usluga, lekara, rasporeda i cenovnika.</p>

      <form onSubmit={posalji} className="mt-8 space-y-4 rounded-2xl border border-line bg-paper p-6">
        <label className="block">
          <span className="mb-1 block font-bold">Korisničko ime</span>
          <input value={ime} onChange={(e) => setIme(e.target.value)} required autoComplete="username" autoFocus
            className="w-full rounded-md border border-line bg-mist px-3 py-2" />
        </label>
        <label className="block">
          <span className="mb-1 block font-bold">Lozinka</span>
          <input type="password" value={lozinka} onChange={(e) => setLozinka(e.target.value)} required
            autoComplete="current-password" aria-invalid={!!greska}
            className="w-full rounded-md border border-line bg-mist px-3 py-2 aria-[invalid=true]:border-danger" />
        </label>
        {greska && <p role="alert" className="text-sm text-danger">{greska}</p>}
        <button disabled={salje}
          className="w-full rounded-full bg-accent-fill px-6 py-2.5 font-bold text-white hover:bg-accent-press disabled:opacity-50">
          {salje ? 'Prijavljujem…' : 'Prijavi se'}
        </button>
      </form>
      <p className="mt-4 text-sm text-muted">Pacijentima nalog ne treba: svoje zakazivanje otvaraju kodom rezervacije i email adresom.</p>
    </div>
  )
}
