import { useEffect, useRef, useState } from 'react'
import { API } from './api'

export type StanjeVeze = 'povezivanje' | 'uzivo' | 'prekinuto'

/**
 * Pretplata na SSE kanal A2 backenda. EventSource se sam ponovo povezuje kad veza pukne,
 * pa ovde samo pratimo stanje i javljamo kad treba ponovo učitati izveštaj.
 */
export function useOsvezavanja(osvezi: () => void): StanjeVeze {
  const [stanje, setStanje] = useState<StanjeVeze>('povezivanje')
  const poslednji = useRef(osvezi)
  poslednji.current = osvezi

  useEffect(() => {
    const izvor = new EventSource(`${API}/izvestaji/osvezavanja`)
    izvor.addEventListener('povezano', () => {
      setStanje('uzivo')
      // Posle ponovnog povezivanja možda smo propustili događaje – učitaj sveže
      poslednji.current()
    })
    izvor.addEventListener('osvezi', () => poslednji.current())
    izvor.onerror = () => setStanje(izvor.readyState === EventSource.CLOSED ? 'prekinuto' : 'povezivanje')
    return () => izvor.close()
  }, [])

  return stanje
}
