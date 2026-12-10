export const API = 'http://localhost:5152/api'

/** Greška sa porukom iz ProblemDetails odgovora backenda (detail ili validacione greške). */
export class ApiGreska extends Error {
  constructor(public status: number, poruka: string, public polja: Record<string, string[]> = {}) {
    super(poruka)
  }
}

export async function zahtev<T>(putanja: string, init?: RequestInit): Promise<T> {
  const odg = await fetch(API + putanja, {
    ...init,
    headers: { 'Content-Type': 'application/json', ...init?.headers },
  })
  if (!odg.ok) {
    let telo: { title?: string; detail?: string; errors?: Record<string, string[]> } = {}
    try { telo = await odg.json() } catch { /* prazno telo */ }
    const polja = telo.errors ?? {}
    const poruka = telo.detail ?? Object.values(polja).flat()[0] ?? telo.title ?? `Greška ${odg.status}`
    throw new ApiGreska(odg.status, poruka, polja)
  }
  return odg.status === 204 ? (undefined as T) : odg.json()
}
