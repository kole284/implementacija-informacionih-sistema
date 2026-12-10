import type { ReactNode } from 'react'
import { sifarnik } from '../api/servisi'
import type { CenovnikDto, LekarDto, OsiguranjeDto, SmenaDto, UslugaDto, ValutaDto } from '../api/modeli'
import { datumKratko } from '../vreme'

/** Opis jednog polja forme. Opcije za izbor se učitavaju iz drugog šifarnika (npr. lekari za smenu). */
export type Polje =
  | { kljuc: string; naziv: string; tip: 'tekst' | 'dugTekst' | 'broj' | 'datum' | 'vreme'; obavezno?: boolean; pomoc?: string }
  | { kljuc: string; naziv: string; tip: 'izbor' | 'viseIzbora'; opcije: () => Promise<{ id: number; naziv: string }[]>; obavezno?: boolean }
  | { kljuc: string; naziv: string; tip: 'cene' }

export type Forma = Record<string, unknown>

export type Sifarnik = {
  naziv: string
  jednina: string
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  api: ReturnType<typeof sifarnik<any, any>>
  kolone: { naslov: string; prikaz: (x: any) => ReactNode; desno?: boolean }[]
  polja: Polje[]
  /** DTO → vrednosti forme (za izmenu) */
  uFormu: (x: any) => Forma
  /** vrednosti forme → telo zahteva */
  uZahtev: (f: Forma) => unknown
  naslovStavke: (x: any) => string
}

const prazno = (v: unknown) => (v === '' || v === undefined ? null : v)
const aktivneUsluge = () =>
  sifarnik<UslugaDto, unknown>('usluge').sve('Aktivan').then((l) => l.map((u) => ({ id: u.id, naziv: u.naziv })))

export const sifarnici: Record<string, Sifarnik> = {
  usluge: {
    naziv: 'Usluge', jednina: 'uslugu',
    api: sifarnik<UslugaDto, unknown>('usluge'),
    kolone: [
      { naslov: 'Naziv', prikaz: (u: UslugaDto) => u.naziv },
      { naslov: 'Trajanje', prikaz: (u: UslugaDto) => `${u.trajanjeMin} min`, desno: true },
    ],
    polja: [
      { kljuc: 'naziv', naziv: 'Naziv', tip: 'tekst', obavezno: true },
      { kljuc: 'opis', naziv: 'Opis', tip: 'dugTekst' },
      { kljuc: 'trajanjeMin', naziv: 'Trajanje (min)', tip: 'broj', obavezno: true, pomoc: 'Od 5 do 240, deljivo sa 5.' },
    ],
    uFormu: (u: UslugaDto) => ({ naziv: u.naziv, opis: u.opis ?? '', trajanjeMin: u.trajanjeMin }),
    uZahtev: (f) => ({ naziv: f.naziv, opis: prazno(f.opis), trajanjeMin: Number(f.trajanjeMin) }),
    naslovStavke: (u: UslugaDto) => u.naziv,
  },
  lekari: {
    naziv: 'Lekari', jednina: 'lekara',
    api: sifarnik<LekarDto, unknown>('lekari'),
    kolone: [
      { naslov: 'Ime i prezime', prikaz: (l: LekarDto) => `${l.ime} ${l.prezime}` },
      { naslov: 'Licenca', prikaz: (l: LekarDto) => l.brojLicence },
      { naslov: 'Usluge', prikaz: (l: LekarDto) => l.usluge.map((u) => u.naziv).join(', ') || '—' },
    ],
    polja: [
      { kljuc: 'ime', naziv: 'Ime', tip: 'tekst', obavezno: true },
      { kljuc: 'prezime', naziv: 'Prezime', tip: 'tekst', obavezno: true },
      { kljuc: 'brojLicence', naziv: 'Broj licence', tip: 'tekst', obavezno: true },
      { kljuc: 'email', naziv: 'Email', tip: 'tekst' },
      { kljuc: 'telefon', naziv: 'Telefon', tip: 'tekst' },
      { kljuc: 'uslugeIds', naziv: 'Usluge koje obavlja', tip: 'viseIzbora', opcije: aktivneUsluge },
    ],
    uFormu: (l: LekarDto) => ({
      ime: l.ime, prezime: l.prezime, brojLicence: l.brojLicence, email: l.email ?? '', telefon: l.telefon ?? '',
      uslugeIds: l.usluge.map((u) => u.id),
    }),
    uZahtev: (f) => ({
      ime: f.ime, prezime: f.prezime, brojLicence: f.brojLicence, email: prazno(f.email), telefon: prazno(f.telefon),
      uslugeIds: (f.uslugeIds as number[] | undefined) ?? [],
    }),
    naslovStavke: (l: LekarDto) => `${l.ime} ${l.prezime}`,
  },
  smene: {
    naziv: 'Raspored rada', jednina: 'smenu',
    api: sifarnik<SmenaDto, unknown>('smene'),
    kolone: [
      { naslov: 'Lekar', prikaz: (s: SmenaDto) => s.lekar },
      { naslov: 'Datum', prikaz: (s: SmenaDto) => datumKratko(s.datum) },
      { naslov: 'Vreme', prikaz: (s: SmenaDto) => `${s.vremeOd.slice(0, 5)}–${s.vremeDo.slice(0, 5)}`, desno: true },
    ],
    polja: [
      {
        kljuc: 'lekarId', naziv: 'Lekar', tip: 'izbor', obavezno: true,
        opcije: () => sifarnik<LekarDto, unknown>('lekari').sve().then((l) => l.map((x) => ({ id: x.id, naziv: `${x.ime} ${x.prezime}` }))),
      },
      { kljuc: 'datum', naziv: 'Datum', tip: 'datum', obavezno: true },
      { kljuc: 'vremeOd', naziv: 'Od', tip: 'vreme', obavezno: true },
      { kljuc: 'vremeDo', naziv: 'Do', tip: 'vreme', obavezno: true },
    ],
    uFormu: (s: SmenaDto) => ({ lekarId: s.lekarId, datum: s.datum, vremeOd: s.vremeOd.slice(0, 5), vremeDo: s.vremeDo.slice(0, 5) }),
    uZahtev: (f) => ({
      lekarId: Number(f.lekarId), datum: f.datum,
      vremeOd: `${f.vremeOd}:00`.slice(0, 8), vremeDo: `${f.vremeDo}:00`.slice(0, 8),
    }),
    naslovStavke: (s: SmenaDto) => `${s.lekar}, ${datumKratko(s.datum)}`,
  },
  cenovnici: {
    naziv: 'Cenovnici', jednina: 'cenovnik',
    api: sifarnik<CenovnikDto, unknown>('cenovnici'),
    kolone: [
      { naslov: 'Naziv', prikaz: (c: CenovnikDto) => c.naziv },
      { naslov: 'Važi', prikaz: (c: CenovnikDto) => `${datumKratko(c.vaziOd)} – ${c.vaziDo ? datumKratko(c.vaziDo) : 'do daljnjeg'}` },
      { naslov: 'Stavki', prikaz: (c: CenovnikDto) => c.stavke.length, desno: true },
    ],
    polja: [
      { kljuc: 'naziv', naziv: 'Naziv', tip: 'tekst', obavezno: true },
      { kljuc: 'vaziOd', naziv: 'Važi od', tip: 'datum', obavezno: true },
      { kljuc: 'vaziDo', naziv: 'Važi do (prazno = do daljnjeg)', tip: 'datum' },
      { kljuc: 'stavke', naziv: 'Cene usluga (RSD)', tip: 'cene' },
    ],
    uFormu: (c: CenovnikDto) => ({
      naziv: c.naziv, vaziOd: c.vaziOd, vaziDo: c.vaziDo ?? '',
      stavke: Object.fromEntries(c.stavke.map((s) => [s.uslugaId, String(s.cenaRsd)])),
    }),
    uZahtev: (f) => ({
      naziv: f.naziv, vaziOd: f.vaziOd, vaziDo: prazno(f.vaziDo),
      stavke: Object.entries((f.stavke as Record<string, string>) ?? {})
        .filter(([, c]) => c !== '')
        .map(([id, c]) => ({ uslugaId: Number(id), cenaRsd: Number(c) })),
    }),
    naslovStavke: (c: CenovnikDto) => c.naziv,
  },
  osiguranja: {
    naziv: 'Osiguravajuće kuće', jednina: 'osiguravajuću kuću',
    api: sifarnik<OsiguranjeDto, unknown>('osiguranja'),
    kolone: [
      { naslov: 'Naziv', prikaz: (o: OsiguranjeDto) => o.naziv },
      { naslov: 'PIB', prikaz: (o: OsiguranjeDto) => o.pib },
      { naslov: 'Pokriće', prikaz: (o: OsiguranjeDto) => `${o.procenatPokrica}%`, desno: true },
    ],
    polja: [
      { kljuc: 'naziv', naziv: 'Naziv', tip: 'tekst', obavezno: true },
      { kljuc: 'pib', naziv: 'PIB', tip: 'tekst', obavezno: true, pomoc: '9 cifara.' },
      { kljuc: 'procenatPokrica', naziv: 'Pokriće (%)', tip: 'broj', obavezno: true },
    ],
    uFormu: (o: OsiguranjeDto) => ({ naziv: o.naziv, pib: o.pib, procenatPokrica: o.procenatPokrica }),
    uZahtev: (f) => ({ naziv: f.naziv, pib: f.pib, procenatPokrica: Number(f.procenatPokrica) }),
    naslovStavke: (o: OsiguranjeDto) => o.naziv,
  },
  valute: {
    naziv: 'Valute', jednina: 'valutu',
    api: sifarnik<ValutaDto, unknown>('valute'),
    kolone: [
      { naslov: 'Kod', prikaz: (v: ValutaDto) => <b>{v.kod}</b> },
      { naslov: 'Naziv', prikaz: (v: ValutaDto) => v.naziv },
      { naslov: 'Simbol', prikaz: (v: ValutaDto) => v.simbol ?? '—', desno: true },
    ],
    polja: [
      { kljuc: 'kod', naziv: 'Kod (ISO 4217)', tip: 'tekst', obavezno: true, pomoc: 'Tri slova, npr. EUR.' },
      { kljuc: 'naziv', naziv: 'Naziv', tip: 'tekst', obavezno: true },
      { kljuc: 'simbol', naziv: 'Simbol', tip: 'tekst' },
    ],
    uFormu: (v: ValutaDto) => ({ kod: v.kod, naziv: v.naziv, simbol: v.simbol ?? '' }),
    uZahtev: (f) => ({ kod: String(f.kod ?? '').toUpperCase(), naziv: f.naziv, simbol: prazno(f.simbol) }),
    naslovStavke: (v: ValutaDto) => v.kod,
  },
}

export const ceneOpcije = () =>
  sifarnik<UslugaDto, unknown>('usluge').sve().then((l) => l.filter((u) => u.status !== 'Pasivan'))
