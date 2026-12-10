// TypeScript slika DTO-ova iz KlinikaA1.Services.Interfaces (JSON je camelCase, enumi su stringovi).

export type StatusSifarnika = 'UObradi' | 'Aktivan' | 'Pasivan'
export type StatusZakazivanja = 'UObradi' | 'Aktivno' | 'Odbijeno' | 'Otkazano'

export type UslugaDto = { id: number; naziv: string; opis: string | null; trajanjeMin: number; status: StatusSifarnika }
export type LekarDto = {
  id: number; brojLicence: string; ime: string; prezime: string; email: string | null; telefon: string | null
  status: StatusSifarnika; usluge: { id: number; naziv: string }[]
}
export type SmenaDto = {
  id: number; lekarId: number; lekar: string; datum: string; vremeOd: string; vremeDo: string; status: StatusSifarnika
}
export type CenovnikDto = {
  id: number; naziv: string; vaziOd: string; vaziDo: string | null; status: StatusSifarnika
  stavke: { uslugaId: number; usluga: string; cenaRsd: number }[]
}
export type OsiguranjeDto = { id: number; naziv: string; pib: string; procenatPokrica: number; status: StatusSifarnika }
export type ValutaDto = { id: number; kod: string; naziv: string; simbol: string | null; status: StatusSifarnika }

export type PonudaUsluge = { id: number; naziv: string; opis: string | null; trajanjeMin: number; cenaRsd: number }
export type Termin = { pocetak: string; kraj: string }
export type TerminiLekara = { lekarId: number; lekar: string; termini: Termin[] }

export type Pacijent = {
  ime: string; prezime: string; jmbg: string; datumRodjenja: string; email: string; telefon: string; adresa: string | null
}
export type StavkaZahtev = { uslugaId: number; lekarId: number; pocetak: string }
export type ZakazivanjeZahtev = {
  pacijent: Pacijent; emailPotvrda: string; osiguravajucaKucaId: number | null; brojPolise: string | null
  valutaId: number; promoKod: string | null; stavke: StavkaZahtev[]
}
export type ZahtevPrihvacen = { kodRezervacije: string; email: string; status: StatusZakazivanja }

export type Zakazivanje = {
  kodRezervacije: string
  status: StatusZakazivanja
  razlogOdbijanja: string | null
  pacijent: Pacijent | null
  osiguravajucaKuca: string | null
  brojPolise: string | null
  obracun: {
    osnovicaRsd: number; popustOsiguranjeRsd: number; popustPromoRsd: number; ukupnoRsd: number
    valuta: string; kurs: number; ukupnoValuta: number
  } | null
  generisaniPromoKod: { kod: string; procenatPopusta: number; status: 'Vazeci' | 'Iskoriscen' | 'Nevazeci'; vaziDo: string } | null
  iskorisceniPromoKod: string | null
  stavke: {
    rb: number; uslugaId: number; usluga: string; lekarId: number; lekar: string; pocetak: string; kraj: string; cenaRsd: number
  }[]
  kreiranoU: string | null
  izmenjenoU: string | null
  otkazanoU: string | null
  mozeSeMenjati: boolean
  rokZaIzmenu: string | null
}
