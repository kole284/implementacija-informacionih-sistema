// Backend radi u UTC; korisniku se sve prikazuje u vremenu klinike.
const zona = 'Europe/Belgrade'

export const datumDan = (iso: string) =>
  new Date(iso).toLocaleDateString('sr-Latn-RS', { timeZone: zona, weekday: 'long', day: 'numeric', month: 'long' })
export const sat = (iso: string) =>
  new Date(iso).toLocaleTimeString('sr-Latn-RS', { timeZone: zona, hour: '2-digit', minute: '2-digit' })
export const datumKratko = (d: string) =>
  new Date(d + (d.length === 10 ? 'T12:00:00' : '')).toLocaleDateString('sr-Latn-RS', { timeZone: zona, day: 'numeric', month: 'numeric', year: 'numeric' })

/** Lokalni datum (YYYY-MM-DD) u zoni klinike za ISO vreme. */
export const lokalniDan = (iso: string) => new Date(iso).toLocaleDateString('sv-SE', { timeZone: zona })

export const danasPlus = (dana: number) => {
  const d = new Date()
  d.setDate(d.getDate() + dana)
  return d.toLocaleDateString('sv-SE', { timeZone: zona })
}

export const rsd = (n: number) => new Intl.NumberFormat('sr-Latn-RS', { maximumFractionDigits: 2 }).format(n) + ' RSD'

/** Prvi radni dan (pon–pet) najmanje `odDana` od danas – smene postoje samo radnim danima. */
export const radniDanPosle = (odDana: number) => {
  let i = odDana
  while ([0, 6].includes(new Date(danasPlus(i) + 'T12:00:00').getDay())) i++
  return danasPlus(i)
}

export const iznos = (n: number, decimala = 2) =>
  new Intl.NumberFormat('sr-Latn-RS', { minimumFractionDigits: decimala, maximumFractionDigits: decimala }).format(n)
