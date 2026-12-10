const zona = 'Europe/Belgrade'

export const danas = () => new Date().toLocaleDateString('sv-SE', { timeZone: zona })

export const pomeri = (datum: string, dana: number) => {
  const d = new Date(datum + 'T12:00:00Z')
  d.setUTCDate(d.getUTCDate() + dana)
  return d.toISOString().slice(0, 10)
}

const d = (s: string) => new Date(s + 'T12:00:00Z')
export const danUNedelji = (s: string) => d(s).toLocaleDateString('sr-Latn-RS', { weekday: 'short', timeZone: 'UTC' })
export const kratko = (s: string) => d(s).toLocaleDateString('sr-Latn-RS', { day: 'numeric', month: 'numeric', timeZone: 'UTC' })
export const dugo = (s: string) =>
  d(s).toLocaleDateString('sr-Latn-RS', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC' })
export const sat = (dt: Date) => dt.toLocaleTimeString('sr-Latn-RS', { timeZone: zona, hour: '2-digit', minute: '2-digit', second: '2-digit' })

export const rsd = (n: number) => new Intl.NumberFormat('sr-Latn-RS', { maximumFractionDigits: 0 }).format(n) + ' RSD'
