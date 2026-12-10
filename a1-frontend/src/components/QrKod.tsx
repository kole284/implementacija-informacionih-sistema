import { QRCodeSVG } from 'qrcode.react'

/**
 * QR kod rezervacije. Kodira link ka „Moje zakazivanje“ sa popunjenim kodom,
 * ali bez email adrese: email je drugi faktor za pristup, pa sam QR (npr. fotografisan
 * na papiru) nije dovoljan da neko otvori tuđe zakazivanje.
 */
export function QrKod({ kod }: { kod: string }) {
  const link = `${window.location.origin}/moje-zakazivanje?kod=${encodeURIComponent(kod)}`
  return (
    <figure className="inline-flex flex-col items-center gap-2 rounded-lg border border-line bg-paper p-3">
      <QRCodeSVG value={link} size={128} level="M" marginSize={2} fgColor="#0d171c" bgColor="#ffffff"
        title={`QR kod rezervacije ${kod}`} />
      <figcaption className="max-w-36 text-center text-sm text-muted">
        Skenirajte da otvorite zakazivanje, uz email adresu.
      </figcaption>
    </figure>
  )
}
