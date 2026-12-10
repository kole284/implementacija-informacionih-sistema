# Model podataka – baza A1 (Custom paket, varijanta C)

Polazište je relacioni model iz APIS projekta (tabele `CustomPaket`, `CustomPregled`, `Lekar`,
`Termin`, `Cenovnik`, `StavkaCenovnika`, `ZdravstvenaUsluga`), prilagođen zahtevima IIS projekta:

| APIS                                  | IIS (A1)                                    | Zašto                                                                 |
|---------------------------------------|---------------------------------------------|-----------------------------------------------------------------------|
| `CustomPaket` + `CustomPregled`       | `Zakazivanje` (zaglavlje) + `StavkaZakazivanja` | Zahtev: ključni objekat je *zaglavlje sa stavkama* u jednoj transakciji |
| Pregled se **briše** pri odustajanju   | Status `Otkazano`, zapis ostaje              | Zahtev: logičko otkazivanje, ostaje u istoriji                         |
| `Termin` kao unapred zadati slotovi    | `RasporedRada` (smena) + termin se izračunava | Provera raspoloživosti i preklapanja postaje stvarna poslovna logika  |
| `Pacijent` (sa nalogom)               | Podaci pacijenta u zaglavlju                | Zahtev: nema korisničkih naloga                                       |
| QR kod                                | `KodRezervacije` + email                    | Zahtev: pristup preko koda i email adrese                             |
| —                                     | `PromoKod`, `Valuta`, `OsiguravajucaKuca`   | Zahtev: promo-kod, valuta po srednjem kursu, šifarnici člana 2        |
| —                                     | `OutboxDogadjaj`                            | Pouzdano objavljivanje događaja na queue (vidi kraj dokumenta)        |

Konvencije: svi ključevi su `int` (identity), novac je `numeric(12,2)` u **RSD** kao baznoj valuti,
vreme je `timestamptz` (UTC u bazi, lokalno na frontendu).

---

## 1. Šifarnici

Svi šifarnici imaju zajednički atribut **`Status`**: `UObradi` → `Aktivan` → `Pasivan`
(i nazad `Pasivan` → `Aktivan`). U ponudi (Search, Create) koriste se samo `Aktivan` objekti.
Brisanja nema.

### Usluga *(pozajmljen šifarnik)*
| Atribut      | Tip           | Napomena                       |
|--------------|---------------|--------------------------------|
| Id           | int PK        |                                |
| Naziv        | varchar(100)  | obavezno, jedinstveno          |
| Opis         | text          |                                |
| TrajanjeMin  | int           | > 0, npr. 30; koristi se za računanje termina |
| Status       | enum          |                                |

### Lekar
| Atribut      | Tip           | Napomena                          |
|--------------|---------------|-----------------------------------|
| Id           | int PK        |                                   |
| BrojLicence  | varchar(20)   | obavezno, jedinstveno             |
| Ime, Prezime | varchar(50)   | obavezno                          |
| Email        | varchar(100)  |                                   |
| Telefon      | varchar(30)   |                                   |
| Status       | enum          |                                   |

**LekarUsluga** (LekarId, UslugaId) – PK složen. Koje usluge lekar obavlja; uređuje se kroz CRU lekara
(master-detail forma).

### RasporedRada
Jedan red = jedna smena lekara jednog dana. Termini se **ne čuvaju unapred**, nego se računaju:
slobodan termin za uslugu je interval `[t, t + TrajanjeMin]` koji je unutar smene i ne preklapa se ni sa
jednom aktivnom stavkom tog lekara.

| Atribut   | Tip      | Napomena                                 |
|-----------|----------|------------------------------------------|
| Id        | int PK   |                                          |
| LekarId   | FK Lekar |                                          |
| Datum     | date     |                                          |
| VremeOd   | time     |                                          |
| VremeDo   | time     | > VremeOd                                |
| Status    | enum     | pasivna smena = lekar odsutan            |

Ograničenje: smene istog lekara istog dana se ne preklapaju (proverava servis).

### CenovnikUsluga + StavkaCenovnika
| CenovnikUsluga | Tip          | Napomena                                       |
|----------------|--------------|------------------------------------------------|
| Id             | int PK       |                                                |
| Naziv          | varchar(100) | npr. „Cenovnik 2027/1“                         |
| VaziOd         | date         |                                                |
| VaziDo         | date null    | null = važi do daljeg                          |
| Status         | enum         |                                                |

| StavkaCenovnika | Tip           | Napomena                       |
|-----------------|---------------|--------------------------------|
| CenovnikId      | FK, PK deo    |                                |
| UslugaId        | FK, PK deo    |                                |
| CenaRsd         | numeric(12,2) | > 0                            |

Pravilo: za bilo koji datum važi **najviše jedan aktivan** cenovnik (periodi se ne preklapaju).

### OsiguravajucaKuca
| Atribut          | Tip          | Napomena                              |
|------------------|--------------|---------------------------------------|
| Id               | int PK       |                                       |
| Naziv            | varchar(100) | obavezno, jedinstveno                 |
| Pib              | varchar(9)   | obavezno, jedinstveno, 9 cifara       |
| ProcenatPokrica  | numeric(5,2) | 0–100; deo cene koji pokriva kuća     |
| Status           | enum         |                                       |

### Valuta
| Atribut | Tip         | Napomena                                       |
|---------|-------------|------------------------------------------------|
| Id      | int PK      |                                                |
| Kod     | char(3)     | ISO 4217 (RSD, EUR, USD…), jedinstveno         |
| Naziv   | varchar(50) |                                                |
| Simbol  | varchar(5)  |                                                |
| Status  | enum        | RSD je bazna i uvek aktivna                    |

---

## 2. Ključni objekat: Zakazivanje custom paketa

### Zakazivanje (zaglavlje)
| Atribut                 | Tip            | Napomena                                                    |
|-------------------------|----------------|-------------------------------------------------------------|
| Id                      | int PK         |                                                             |
| KodRezervacije          | varchar(10)    | nasumičan, jedinstven, npr. `K7QX-92MD`                     |
| **Podaci o pacijentu**  |                |                                                             |
| Ime*, Prezime*          | varchar(50)    |                                                             |
| Jmbg*                   | char(13)       | 13 cifara + kontrolna cifra                                 |
| DatumRodjenja*          | date           | mora da se slaže sa JMBG-om                                 |
| Email*                  | varchar(100)   | format; na formi se unosi dva puta (potvrda)                |
| Telefon*                | varchar(30)    |                                                             |
| Adresa                  | varchar(200)   |                                                             |
| OsiguravajucaKucaId     | FK null        | opciono                                                     |
| BrojPolise              | varchar(30)    | obavezan ako je izabrana osiguravajuća kuća                |
| **Obračun (snapshot)**  |                | čuva se vrednost u trenutku obračuna, ne referenca          |
| OsnovicaRsd             | numeric(12,2)  | zbir cena stavki                                            |
| PopustOsiguranjeRsd     | numeric(12,2)  |                                                             |
| PopustPromoRsd          | numeric(12,2)  |                                                             |
| UkupnoRsd               | numeric(12,2)  |                                                             |
| ValutaId                | FK Valuta      |                                                             |
| Kurs                    | numeric(12,6)  | srednji kurs NBS u trenutku obračuna                        |
| UkupnoValuta            | numeric(12,2)  | UkupnoRsd / Kurs                                            |
| IskorisceniPromoKodId   | FK PromoKod null | promo-kod iskorišćen pri kreiranju                        |
| **Stanje**              |                |                                                             |
| Status                  | enum           | vidi dijagram prelaza stanja                                |
| RazlogOdbijanja         | text null      | popunjava worker ako odbije                                 |
| KreiranoU               | timestamptz    |                                                             |
| IzmenjenoU              | timestamptz null |                                                           |
| OtkazanoU               | timestamptz null |                                                           |
| Verzija                 | xmin (Postgres) | optimistička konkurentnost pri izmeni                      |

### StavkaZakazivanja
| Atribut        | Tip            | Napomena                                         |
|----------------|----------------|--------------------------------------------------|
| Id             | int PK         |                                                  |
| ZakazivanjeId  | FK             | cascade sa zaglavljem                            |
| Rb             | int            | redni broj u paketu                              |
| UslugaId       | FK Usluga      |                                                  |
| LekarId        | FK Lekar       |                                                  |
| RasporedRadaId | FK RasporedRada| smena u koju termin upada                        |
| Pocetak        | timestamptz    |                                                  |
| Kraj           | timestamptz    | Pocetak + Usluga.TrajanjeMin (snapshot)          |
| CenaRsd        | numeric(12,2)  | snapshot iz važećeg cenovnika                    |

### PromoKod
| Atribut                 | Tip            | Napomena                                        |
|-------------------------|----------------|-------------------------------------------------|
| Id                      | int PK         |                                                 |
| Kod                     | varchar(12)    | jedinstven                                      |
| ProcenatPopusta         | numeric(5,2)   | npr. 10                                         |
| GenerisanZaZakazivanjeId| FK             | zakazivanje uz koje je nastao                   |
| Status                  | enum           | `Vazeci` / `Iskoriscen` / `Nevazeci`            |
| VaziDo                  | timestamptz    |                                                 |
| IskoriscenU             | timestamptz null | beleži se trenutak promene statusa            |

Promo-kod se generiše **samo kad zakazivanje postane aktivno** (ne dok je u obradi).
Kad se zakazivanje otkaže, njegov promo-kod prelazi u `Nevazeci` (ako još nije iskorišćen).

---

## 3. Poslovna pravila (provera u worker-u pri Create, u servisu pri Update)

1. Paket ima **najmanje 2, najviše 6** stavki (inače to nije paket).
2. Svaka usluga, lekar, smena, valuta i osiguravajuća kuća moraju biti `Aktivan`.
3. Lekar mora da obavlja izabranu uslugu (`LekarUsluga`).
4. Termin mora biti unutar smene lekara: `Pocetak ≥ smena.Od` i `Kraj ≤ smena.Do`.
5. **Raspoloživost lekara**: nema preklapanja sa stavkama drugih zakazivanja tog lekara koja su
   `UObradi` ili `Aktivno`.
6. **Preklapanje unutar paketa**: dve stavke istog paketa se ne smeju preklapati (pacijent ne može biti
   na dva mesta), uz najmanje 15 min razmaka.
7. **Rokovi**: prva stavka najranije za 24h, najkasnije za 60 dana. Izmena i otkazivanje su dozvoljeni
   najkasnije **24h pre prve stavke** (pravilo iz APIS SK „Otkazivanje paketa“).
8. **Cena**: za svaku stavku cena iz cenovnika važećeg na dan kreiranja →
   `Osnovica − popust osiguranja − popust promo-koda` → konverzija u valutu po kursu.
9. Promo-kod mora biti `Vazeci`, neistekao, i ne sme biti generisan uz zakazivanje sa istim emailom.

Konkurentnost: dva zahteva istovremeno za isti termin rešava to što **worker obrađuje poruke
redom** (jedan potrošač po grupi), a izmenu štiti `Verzija` kolona (optimistic concurrency).

---

## 4. Dijagram prelaza stanja – Zakazivanje

Stanja: `UObradi`, `Aktivno`, `Odbijeno`, `Otkazano`.

```mermaid
stateDiagram-v2
    [*] --> UObradi : Create (API stavlja na queue)
    UObradi --> Aktivno : worker [sva pravila ispunjena]
    UObradi --> Odbijeno : worker [pravilo prekrseno]
    Aktivno --> Aktivno : Update [izmene prolaze pravila i > 24h do prve stavke]
    Aktivno --> Otkazano : Cancel [> 24h do prve stavke]
    Odbijeno --> [*]
    Otkazano --> [*]
```

![Dijagram prelaza stanja: Zakazivanje](dijagrami/stanja-zakazivanje.png)

Izvor: [stanja-zakazivanje.drawio](dijagrami/stanja-zakazivanje.drawio)

Objašnjenje odluka:
- **`UObradi` se ne može menjati ni otkazati.** Zakazivanje je još na queue-u i worker ga nije
  proverio. Korisnik preko Read-a vidi „u obradi“ i čeka ishod (obično delić sekunde).
- **Update ne menja status.** Ako izmenjene stavke ne prolaze pravila, izmena se odbija i zakazivanje
  **ostaje `Aktivno` sa starim stavkama**. Neuspešna izmena ne sme da poništi važeće zakazivanje.
  Update se radi sinhrono (proverava ga API u transakciji), pa korisnik odmah dobija odgovor.
- **`Odbijeno` i `Otkazano` su završna stanja.** Zahtev kaže da se otkazano ne može ponovo aktivirati.
  Korisnik koji želi ponovo da zakaže pravi novo zakazivanje.
- Pri prelazu u `Aktivno` generiše se promo-kod; pri prelazu u `Otkazano` taj promo-kod postaje
  `Nevazeci`, ako još nije iskorišćen.
- Svaki prelaz upisuje događaj u Outbox: `UObradi→Aktivno` = **Kreirano**, `Aktivno→Aktivno` =
  **Izmenjeno**, `Aktivno→Otkazano` = **Otkazano**. Odbijena zakazivanja ne idu u izveštaj
  („broj zakazanih paketa“).

### Dijagram prelaza stanja – šifarnici (zajednički za svih 6)

```mermaid
stateDiagram-v2
    [*] --> UObradi : Create
    UObradi --> UObradi : Update
    UObradi --> Aktivan : Aktiviraj [podaci kompletni]
    Aktivan --> Aktivan : Update
    Aktivan --> Pasivan : Pasiviraj
    Pasivan --> Aktivan : Aktiviraj
    Pasivan --> Pasivan : Update
```

![Dijagram prelaza stanja: šifarnik](dijagrami/stanja-sifarnik.png)

Izvor: [stanja-sifarnik.drawio](dijagrami/stanja-sifarnik.drawio)

Pasivizacija ne dira postojeća zakazivanja (zahtev: „postojeće transakcije ostaju važeće“), ali se
pasivan objekat više ne nudi u Search/Create. Nema završnog stanja jer nema brisanja.

---

## 5. Događaji i Outbox

Svaka promena zakazivanja proizvodi događaj `ZakazivanjeKreirano`, `ZakazivanjeIzmenjeno` ili
`ZakazivanjeOtkazano`. Događaj se upisuje u tabelu **u istoj transakciji** kao i zakazivanje, a
poseban pozadinski proces ga zatim objavljuje na Redis Stream za A2.

### OutboxDogadjaj
| Atribut       | Tip          | Napomena                                       |
|---------------|--------------|------------------------------------------------|
| Id            | uuid PK      | služi i kao ID poruke → A2 je idempotentan     |
| Tip           | varchar(50)  | Kreirano / Izmenjeno / Otkazano                |
| ZakazivanjeId | int          |                                                |
| Payload       | jsonb        | podaci za izveštaj: datum, broj stavki, iznos… |
| NastaloU      | timestamptz  |                                                |
| ObjavljenoU   | timestamptz null | null = još nije objavljen                  |

Zašto ne objaviti direktno na queue iz servisa: ako se baza upiše, a objava na Redis pukne (ili
obrnuto), A1 i A2 se trajno raziđu. Outbox to rešava jer je „upiši stanje + upiši događaj“ jedna
atomska operacija.

---

## 6. ER dijagram

```mermaid
erDiagram
    USLUGA ||--o{ LEKAR_USLUGA : ""
    LEKAR ||--o{ LEKAR_USLUGA : ""
    LEKAR ||--o{ RASPORED_RADA : "ima smene"
    CENOVNIK_USLUGA ||--|{ STAVKA_CENOVNIKA : "sadrzi"
    USLUGA ||--o{ STAVKA_CENOVNIKA : "ima cenu"
    ZAKAZIVANJE ||--|{ STAVKA_ZAKAZIVANJA : "sadrzi 2-6"
    USLUGA ||--o{ STAVKA_ZAKAZIVANJA : ""
    LEKAR ||--o{ STAVKA_ZAKAZIVANJA : ""
    RASPORED_RADA ||--o{ STAVKA_ZAKAZIVANJA : "termin u smeni"
    OSIGURAVAJUCA_KUCA |o--o{ ZAKAZIVANJE : "pokriva"
    VALUTA ||--o{ ZAKAZIVANJE : "placa se u"
    ZAKAZIVANJE ||--o| PROMO_KOD : "generise"
    PROMO_KOD |o--o{ ZAKAZIVANJE : "iskoriscen u"
    ZAKAZIVANJE ||--o{ OUTBOX_DOGADJAJ : "proizvodi"
```

---

## 7. Šta ide u Redis keš

| Ključ                                  | Sadržaj                         | Poništava se kad…                       |
|----------------------------------------|---------------------------------|-----------------------------------------|
| `usluge:aktivne`                       | lista aktivnih usluga           | izmena/promena statusa usluge           |
| `valute:aktivne`, `osiguranja:aktivna` | male liste za padajuće menije   | izmena tog šifarnika                    |
| `lekari:usluga:{id}`                   | lekari koji rade uslugu         | izmena lekara ili LekarUsluga           |
| `cenovnik:vazeci`                      | stavke važećeg cenovnika        | izmena cenovnika                        |
| `termini:{lekarId}:{datum}`            | slobodni termini (kratak TTL)   | novo/izmenjeno/otkazano zakazivanje tog lekara tog dana |
| `kurs:{valuta}:{datum}`                | srednji kurs                    | TTL do kraja dana (kurs se menja dnevno)|

## 8. UML dijagrami (draw.io)

Izvorni `.drawio` fajlovi se otvaraju u draw.io (desktop ili app.diagrams.net); PNG je izvoz za dokumentaciju.

### Dijagram klasa – šifarnici

![Dijagram klasa: šifarnici](dijagrami/klase-sifarnici.png)

Izvor: [klase-sifarnici.drawio](dijagrami/klase-sifarnici.drawio)

### Dijagram klasa – zakazivanje custom paketa

![Dijagram klasa: zakazivanje](dijagrami/klase-zakazivanje.png)

Izvor: [klase-zakazivanje.drawio](dijagrami/klase-zakazivanje.drawio)

### Dijagram sekvenci – asinhrono kreiranje (SK Create)

![Dijagram sekvenci: kreiranje](dijagrami/sekvenca-kreiranje.png)

Izvor: [sekvenca-kreiranje.drawio](dijagrami/sekvenca-kreiranje.drawio)
