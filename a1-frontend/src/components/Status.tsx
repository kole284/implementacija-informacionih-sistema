import type { StatusSifarnika, StatusZakazivanja } from '../api/modeli'

const izgled: Record<string, { tekst: string; klasa: string }> = {
  UObradi: { tekst: 'U obradi', klasa: 'bg-amber-soft text-amber' },
  Aktivan: { tekst: 'Aktivan', klasa: 'bg-lagoon-soft text-lagoon' },
  Aktivno: { tekst: 'Potvrđeno', klasa: 'bg-lagoon-soft text-lagoon' },
  Pasivan: { tekst: 'Pasivan', klasa: 'bg-line/60 text-muted' },
  Otkazano: { tekst: 'Otkazano', klasa: 'bg-line/60 text-muted' },
  Odbijeno: { tekst: 'Odbijeno', klasa: 'bg-danger/10 text-danger' },
}

export function Status({ status }: { status: StatusSifarnika | StatusZakazivanja }) {
  const s = izgled[status]
  return <span className={`inline-block rounded-full px-2.5 py-0.5 text-sm font-bold ${s.klasa}`}>{s.tekst}</span>
}
