export const API = 'http://localhost:5252/api'

/** Administracija u A1 – posebna aplikacija, ovde samo link. */
export const A1_ADMIN_URL: string = import.meta.env.VITE_A1_ADMIN_URL ?? 'http://localhost:3000/admin'

export type Grupisanje = 'DatumZakazivanja' | 'DatumTermina'

export type Dan = { datum: string; zakazano: number; aktivno: number; otkazano: number; prihodRsd: number }

export type Izvestaj = {
  grupisanje: Grupisanje; od: string; do: string
  ukupnoZakazano: number; ukupnoAktivno: number; ukupnoOtkazano: number; ukupnoPrihodRsd: number
  dani: Dan[]
}

export async function ucitajIzvestaj(grupisanje: Grupisanje, od: string, doDana: string): Promise<Izvestaj> {
  let odg: Response
  try {
    odg = await fetch(`${API}/izvestaji/custom-paketi-po-danima?grupisanje=${grupisanje}&od=${od}&do=${doDana}`)
  } catch {
    throw new Error('Server sa izveštajima ne odgovara.')
  }
  if (!odg.ok) {
    const telo = await odg.json().catch(() => ({}))
    throw new Error(telo.detail ?? `Izveštaj nije dostupan (HTTP ${odg.status}).`)
  }
  return odg.json()
}
