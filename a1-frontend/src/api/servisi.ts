import { zahtev } from './klijent'
import type {
  PonudaUsluge, StatusSifarnika, TerminiLekara, ZahtevPrihvacen, Zakazivanje, ZakazivanjeZahtev, StavkaZahtev,
} from './modeli'

const json = (telo: unknown, method = 'POST'): RequestInit => ({ method, body: JSON.stringify(telo) })

/** Isti CRU + status interfejs za svih šest šifarnika (prati generički SifarnikController na backendu). */
export function sifarnik<TDto, TZahtev>(ruta: string) {
  return {
    sve: (status?: StatusSifarnika) => zahtev<TDto[]>(`/${ruta}${status ? `?status=${status}` : ''}`),
    jedan: (id: number) => zahtev<TDto>(`/${ruta}/${id}`),
    kreiraj: (z: TZahtev) => zahtev<TDto>(`/${ruta}`, json(z)),
    izmeni: (id: number, z: TZahtev) => zahtev<TDto>(`/${ruta}/${id}`, json(z, 'PUT')),
    aktiviraj: (id: number) => zahtev<TDto>(`/${ruta}/${id}/aktiviraj`, { method: 'POST' }),
    pasiviraj: (id: number) => zahtev<TDto>(`/${ruta}/${id}/pasiviraj`, { method: 'POST' }),
  }
}

export const ponuda = {
  usluge: () => zahtev<PonudaUsluge[]>('/ponuda/usluge'),
  termini: (uslugaId: number, datum: string) =>
    zahtev<TerminiLekara[]>(`/ponuda/termini?uslugaId=${uslugaId}&datum=${datum}`),
}

const kodUrl = (kod: string) => `/zakazivanja/${encodeURIComponent(kod)}`

export const zakazivanja = {
  kreiraj: (z: ZakazivanjeZahtev) => zahtev<ZahtevPrihvacen>('/zakazivanja', json(z)),
  procitaj: (kod: string, email: string) =>
    zahtev<Zakazivanje>(`${kodUrl(kod)}?email=${encodeURIComponent(email)}`),
  izmeni: (kod: string, email: string, stavke: StavkaZahtev[]) =>
    zahtev<Zakazivanje>(kodUrl(kod), json({ email, stavke }, 'PUT')),
  otkazi: (kod: string, email: string) => zahtev<Zakazivanje>(`${kodUrl(kod)}/otkazi`, json({ email })),
}
