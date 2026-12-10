import { QRCodeSVG } from 'qrcode.react'

/**
 * QR kod rezervacije. Kodira link ka „Moje zakazivanje“ sa popunjenim kodom,
 * ali bez email adrese: email je drugi faktor za pristup, pa sam QR (npr. fotografisan
 * na papiru) nije dovoljan da neko otvori tuđe zakazivanje.
 */
export function QrKod({ kod }: { kod: string }) {
  const link = `${window.location.origin}/moje-zakazivanje?kod=${encodeURIComponent(kod)}`
  return (
    <figure className="flex flex-col items-center gap-2">
      <div className="rounded-xl bg-white p-2">
        <QRCodeSVG value={link} size={120} level="M" marginSize={1} fgColor="#0d171c" bgColor="#ffffff"
          title={`QR kod rezervacije ${kod}`} />
      </div>
      <figcaption className="max-w-36 text-center text-xs text-muted">
        Skenirajte na prijemu ili da otvorite zakazivanje, uz email.
      </figcaption>
    </figure>
  )
}
