# Slučajevi korišćenja – A1, custom paket (Član 2, varijanta C)

Akteri:

- **Pacijent**: neregistrovani korisnik. Autentifikacije nema, po zahtevu zadatka. Svom zakazivanju pristupa preko koda rezervacije i email adrese.
- **Administrator**: član osoblja sa nalogom. Prijavljuje se korisničkim imenom i lozinkom (`POST /api/prijava`, HttpOnly kolačić sa ulogom Admin) i održava šifarnike.
- **Worker A1**: sistemski akter. Obrađuje zahteve sa queue-a.
- **Kurs NBS**: spoljni sistem koji daje srednji kurs.

Ključni objekat je **Zakazivanje custom paketa**: zaglavlje plus 2–6 stavki (usluga, lekar, termin). Statusi su `UObradi → Aktivno | Odbijeno`, zatim `Aktivno → Otkazano`. Dijagram prelaza stanja je u [model-a1.md](model-a1.md#4-dijagram-prelaza-stanja--zakazivanje).

Konvencija za greške u svim SK:

- **400**: neispravan format. Poruka se prikazuje uz polje.
- **404**: objekat ne postoji, ili se kod i email ne poklapaju.
- **409**: neko je istovremeno izmenio isto zakazivanje (SK4).
- **401**: šifarnik bez prijave, ili istekla sesija (SK6–SK9). Frontend vodi na stranu za prijavu.
- **422**: prekršeno poslovno pravilo. Poruka se prikazuje iznad forme.
- **429**: više od 5 pokušaja prijave u minuti sa iste IP adrese.

---

## SK1 – Pretraga ponude (Search)

**Akter:** Pacijent  
**Preduslov:** postoji važeći aktivan cenovnik.  
**Postuslov:** nema promena u sistemu.

**Osnovni tok**

1. Pacijent otvara početnu stranu ili korak 1 čarobnjaka „Zakaži paket“.
2. Sistem prikazuje aktivne usluge sa trajanjem i cenom iz važećeg cenovnika (`GET /api/ponuda/usluge`). Ponuda se čita iz Redis keša.
3. Pacijent bira uslugu i dan.
4. Sistem prikazuje slobodne termine po lekarima (`GET /api/ponuda/termini?uslugaId&datum`). Termini se nude samo:
   - od aktivnih lekara koji obavljaju tu uslugu,
   - unutar njihovih aktivnih smena,
   - bez preklapanja sa zakazivanjima tog lekara koja su `UObradi` ili `Aktivno`.
5. Pacijent bira termin i ponavlja korake 3–5 za svaku sledeću uslugu, najviše do 6 usluga.

**Alternativni tokovi**

- 2a. Nema važećeg cenovnika. Sistem prikazuje da ponuda trenutno nije dostupna.
- 4a. Za izabrani dan nema slobodnih termina. Sistem to prikazuje, a pacijent bira drugi dan (povratak na 3).
- 5a. Izabrani termin se preklapa sa već izabranom stavkom ili je od nje udaljen manje od 15 min. Sistem ga ne nudi (filter na klijentu).

---

## SK2 – Kreiranje zakazivanja custom paketa (Create, asinhrono)

**Akter:** Pacijent, Worker A1, Kurs NBS  
**Preduslov:** pacijent je izabrao 2–6 stavki (SK1).  
**Postuslov:**

- Zakazivanje je trajno upisano kao `Aktivno` ili `Odbijeno`.
- Kod `Aktivno`: postoji generisan promo-kod, iskorišćeni promo-kod je u statusu `Iskoriscen`, a u outbox je upisan događaj `ZakazivanjeKreirano`.

**Osnovni tok**

1. Pacijent unosi podatke:
   - obavezni: ime, prezime, JMBG, datum rođenja, email, **ponovljen email**, telefon;
   - opcioni: adresa.
2. Pacijent bira valutu i, po želji, osiguravajuću kuću sa brojem polise i promo-kod.
3. Sistem prikazuje pregled stavki i procenu cene. Pacijent potvrđuje.
4. API proverava format (FluentValidation):
   - ime i prezime sadrže samo slova, najviše 50 znakova;
   - JMBG ima 13 cifara, ispravnu kontrolnu cifru i slaže se sa datumom rođenja;
   - datum rođenja je u prošlosti;
   - email je ispravan i poklapa se sa potvrdom;
   - telefon je ispravan;
   - ima 2–6 stavki;
   - broj polise je obavezan ako je izabrana osiguravajuća kuća.
5. API generiše jedinstven kod rezervacije (`XXXX-XXXX`, bez dvosmislenih znakova), objavljuje zahtev na Redis Stream `zakazivanja:zahtevi` i vraća **202 Accepted** sa kodom i statusom `UObradi`.
6. Sistem prikazuje kod rezervacije i stranicu „Moje zakazivanje“, koja proverava ishod na svakih 1,5 s.
7. Worker preuzima zahtev (`XREADGROUP`, grupa `a1-worker`), otvara transakciju i uzima advisory lock.
8. Worker proverava poslovna pravila:
   - sve usluge, lekari, smene, valuta i osiguravajuća kuća su aktivni;
   - lekar obavlja izabranu uslugu;
   - termin je unutar smene lekara;
   - lekar je u tom terminu slobodan;
   - stavke paketa se ne preklapaju i između njih ima bar 15 min;
   - prvi termin je najranije za 24 h, a poslednji najkasnije za 60 dana;
   - promo-kod je važeći i nije generisan za istog pacijenta.
9. Worker računa cenu:
   - osnovica je zbir cena iz važećeg cenovnika;
   - od nje se oduzimaju popust osiguranja i popust promo-koda;
   - ostatak se preračunava u izabranu valutu po srednjem kursu (Kurs NBS, keš 24 h).
10. Worker u **jednoj transakciji** upisuje:
    - zaglavlje i sve stavke u statusu `Aktivno`;
    - nov promo-kod (10% popusta, važi 90 dana);
    - status `Iskoriscen` za upotrebljeni promo-kod;
    - outbox događaj `ZakazivanjeKreirano`.
11. Worker potvrđuje poruku (`XACK`). OutboxPublisher objavljuje događaj na `zakazivanja:dogadjaji`, a A2 ga preuzima.
12. Pacijent na „Moje zakazivanje“ vidi status **Potvrđeno**, obračun, generisani promo-kod i QR kod.

**Alternativni tokovi**

- 4a. Format nije ispravan. API vraća **400** sa greškama po poljima, a čarobnjak se vraća na korak sa greškom. Na queue se ništa ne objavljuje.
- 8a. Prekršeno je poslovno pravilo (npr. „Lekar … ne obavlja uslugu …“, „Promo-kod … nije važeći“, zauzet termin). Worker upisuje zakazivanje kao **`Odbijeno`** sa razlogom. Bez stavki, bez promo-koda i bez događaja. Pacijent kroz SK3 vidi status „Odbijeno“ i razlog.
- 9a. Kurs NBS nije dostupan, a keša nema. Obrada se ponavlja. Posle 5 neuspešnih pokušaja poruka ide u DLQ (`zakazivanja:zahtevi:dlq`), a zakazivanje ostaje `UObradi` uz zapis u logu.
- 7a. Worker je bio ugašen. Po pokretanju prvo obrađuje nepotvrđene poruke (čita od `0`), pa nove (`>`), tako da se nijedan zahtev ne gubi.

---

## SK3 – Pregled zakazivanja (Read)

**Akter:** Pacijent  
**Preduslov:** pacijent zna kod rezervacije i email.  
**Postuslov:** nema promena.

**Osnovni tok**

1. Pacijent na „Moje zakazivanje“ unosi kod i email, ili skenira QR kod koji popuni kod, pa unosi email.
2. Sistem vraća zakazivanje (`GET /api/zakazivanja/{kod}?email`): status, stavke sa lekarima i terminima, obračun u RSD i izabranoj valuti, generisani promo-kod.
3. Sistem prikazuje termine kao raspored po danima. Ako je status `Aktivno`, prikazuje i QR kod, a ako rok dozvoljava, i dugmad „Promeni termine“ i „Otkaži“.

**Alternativni tokovi**

- 2a. Kod i email se ne poklapaju. Sistem vraća **404** i ne otkriva da li kod postoji.
- 2b. Status je `UObradi`. Sistem prikazuje da je zahtev u obradi i proverava ponovo na 1,5 s, dok status ne postane `Aktivno` ili `Odbijeno`.
- 2c. Status je `Odbijeno`. Sistem prikazuje razlog odbijanja.

---

## SK4 – Izmena zakazivanja (Update)

**Akter:** Pacijent  
**Preduslov:** zakazivanje je `Aktivno`, a do prve stavke ima više od 24 h.  
**Postuslov:** stavke i obračun su zamenjeni, `IzmenjenoU` je upisan, a u outbox je upisan `ZakazivanjeIzmenjeno`, sve u jednoj transakciji.

**Osnovni tok**

1. Pacijent u SK3 bira „Promeni termine“.
2. Sistem prikazuje postojeće stavke. Pacijent dodaje, uklanja ili menja usluge, lekare i termine, preko istog izbora kao u SK1.
3. Pacijent potvrđuje izmenu (`PUT /api/zakazivanja/{kod}`).
4. Sistem proverava format, rok i ista poslovna pravila kao u SK2, korak 8. Sopstvene stare stavke se ne računaju kao zauzeće.
5. Sistem ponovo računa cenu po važećem cenovniku i kursu, uz zadržane popuste.
6. Sistem upisuje izmenu i prikazuje ažurirano zakazivanje.

**Alternativni tokovi**

- 4a. Do prve stavke je ostalo manje od 24 h. **422** „Izmena nije moguća…“.
- 4b. Prekršeno je pravilo (zauzet termin, lekar ne radi tada…). **422** sa porukom; zakazivanje ostaje nepromenjeno.
- 4c. Neko je u međuvremenu izmenio isto zakazivanje (kolona `Verzija`). **409**; pacijent osvežava prikaz i pokušava ponovo.

---

## SK5 – Otkazivanje zakazivanja (Cancel)

**Akter:** Pacijent  
**Preduslov:** zakazivanje je `Aktivno`, a do prve stavke ima više od 24 h.  
**Postuslov:**

- Zakazivanje je `Otkazano` i ostaje u istoriji, ali se ne može ponovo aktivirati.
- Promo-kod generisan uz njega postaje `Nevazeci`.
- U outbox je upisan `ZakazivanjeOtkazano`.

**Osnovni tok**

1. Pacijent u SK3 bira „Otkaži“ i potvrđuje email (`POST /api/zakazivanja/{kod}/otkazi`).
2. Sistem proverava status i rok, pa u jednoj transakciji upisuje `Otkazano` i `OtkazanoU`, poništava generisani promo-kod i upisuje događaj.
3. Sistem prikazuje zakazivanje u statusu „Otkazano“.

**Alternativni tokovi**

- 2a. Rok je prošao ili status nije `Aktivno`. **422** sa porukom.

---

## SK6–SK9 – Šifarnici (CRU + promena statusa)

Važi za svih šest šifarnika:

| Šifarnik | Ruta | Specifična pravila |
|---|---|---|
| Usluga | `/api/usluge` | naziv je jedinstven; trajanje 5–240 min, deljivo sa 5 |
| Lekar | `/api/lekari` | broj licence je jedinstven; za aktivaciju mora da obavlja bar jednu uslugu |
| Raspored rada (smena) | `/api/smene` | kraj posle početka; lekar nema preklapajuću smenu; aktivira se samo za aktivnog lekara |
| Cenovnik usluga (sa stavkama) | `/api/cenovnici` | ista usluga ne sme dvaput; period važenja se ne sme preklapati sa drugim aktivnim cenovnikom; za aktivaciju mora imati stavke |
| Osiguravajuća kuća | `/api/osiguranja` | PIB je jedinstven; procenat pokrića 0–100 |
| Valuta | `/api/valute` | kod (ISO 4217) je jedinstven; bazna valuta RSD se ne može menjati ni pasivizirati |

**Akter:** Administrator  
**Preduslov:** administrator je prijavljen. Bez prijave svi `/api/{sifarnik}` endpointi (i čitanje i izmene) vraćaju 401, a `/admin` u frontendu vodi na `/prijava`. Pacijentu potrebni aktivni podaci (osiguranja, valute) idu preko javnog `/api/ponuda`.  
**Stanja:** `UObradi → Aktivan ⇄ Pasivan`. Dijagram je u [model-a1.md](model-a1.md#dijagram-prelaza-stanja--šifarnici-zajednički-za-svih-6).

### SK6 – Kreiranje objekta šifarnika (Create)

1. Administrator otvara šifarnik u „Administraciji“ i bira „Dodaj“.
2. Unosi podatke i potvrđuje (`POST`).
3. Sistem proverava format (400) i pravila iz tabele (422), upisuje objekat u statusu **`UObradi`** i poništava keš tog šifarnika.

Objekat u statusu `UObradi` se ne nudi pacijentima.

### SK7 – Pregled liste (ReadAll)

1. Administrator otvara šifarnik.
2. Sistem prikazuje sve objekte, sa filterom po statusu (`GET ?status=`). Aktivni se čitaju iz Redis keša.

### SK8 – Izmena objekta (Update)

1. Administrator bira „Izmeni“ na objektu, menja podatke i potvrđuje (`PUT /{id}`).
2. Sistem proverava format i pravila iz tabele, upisuje izmenu i poništava keš.
   - 2a. Prekršeno pravilo (npr. dupli broj licence, preklapanje cenovnika) → **422** sa porukom; objekat ostaje nepromenjen.

### SK9 – Promena statusa (Aktiviraj / Pasiviziraj)

1. Administrator bira „Aktiviraj“ (`POST /{id}/aktiviraj`) ili „Pasiviziraj“ (`POST /{id}/pasiviraj`).
2. Sistem proverava prelaz i spremnost za aktivaciju (npr. lekar ima uslugu, cenovnik ima stavke), upisuje novi status i poništava keš.
   - 2a. Nedozvoljen prelaz (npr. pasivizacija objekta koji nije aktivan, ili pasivizacija RSD) → **422** sa porukom.

Pasivan objekat se ne nudi za nova zakazivanja, ali postojeća zakazivanja koja ga koriste ostaju važeća.
