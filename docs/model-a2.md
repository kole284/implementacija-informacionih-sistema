# Model podataka – baza A2 (Portal za izveštavanje)

A2 ima **sopstvenu bazu** (`iis_a2`, poseban Postgres kontejner) i nema nikakav pristup bazi A1.
Podatke dobija isključivo kroz događaje koje A1 objavljuje na Redis Stream `zakazivanja:dogadjaji`.
Šema je *read model* (CQRS): denormalizovana i prilagođena upitima izveštaja, bez šifarnika i stavki.

## ZakazivanjeIzvestaj
Jedan red po zakazivanju custom paketa iz A1.

| Atribut            | Tip            | Napomena                                                     |
|--------------------|----------------|--------------------------------------------------------------|
| ZakazivanjeId      | bigint PK      | ID iz A1 (A2 ga ne generiše)                                 |
| KodRezervacije     | varchar(10)    |                                                              |
| Status             | varchar(20)    | `Aktivno` / `Otkazano` (odbijena ne proizvode događaj)       |
| DatumZakazivanja   | date, indeks   | grupisanje „po danu zakazivanja“                             |
| DatumPrvogTermina  | date, indeks   | grupisanje „po danu termina“ (opterećenje klinike)           |
| BrojUsluga         | int            |                                                              |
| UkupnoRsd          | numeric(12,2)  | prihod (računa se samo za aktivna)                           |
| SaOsiguranjem      | bool           |                                                              |
| BrojIzmena         | int            | uvećava se na svaki `ZakazivanjeIzmenjeno`                   |
| DatumOtkazivanja   | date null      |                                                              |
| PoslednjiDogadjajU | timestamptz    | stariji događaj koji stigne kasnije ne prepisuje novije stanje |

## ObradjeniDogadjaj
| Atribut   | Tip          | Napomena                                  |
|-----------|--------------|-------------------------------------------|
| Id        | uuid PK      | ID događaja iz A1 outbox-a                |
| Tip       | varchar(50)  |                                           |
| ObradjenU | timestamptz  |                                           |

## Obrada događaja (idempotentnost)
U **jednoj transakciji**:
1. ako `Id` događaja već postoji u `ObradjeniDogadjaj` → duplikat, ništa se ne menja;
2. upsert u `ZakazivanjeIzvestaj` (samo ako je događaj noviji od `PoslednjiDogadjajU`);
3. upis `Id` u `ObradjeniDogadjaj`.

Tek posle commit-a consumer šalje `XACK`. Ako padne između commit-a i `XACK`-a, poruka se ponovo isporuči,
a korak 1 je prepozna kao duplikat.

## Izveštaj
`GET /api/izvestaji/custom-paketi-po-danima?od=&do=&grupisanje=DatumZakazivanja|DatumTermina`
→ za svaki dan u opsegu (i dane sa nulom): zakazano, aktivno, otkazano, prihod (RSD).

Automatsko osvežavanje: `GET /api/izvestaji/osvezavanja` (Server-Sent Events). Portal drži jednu konekciju
otvorenom i dobija događaj `osvezi` čim consumer primeni novi događaj iz A1.

```mermaid
erDiagram
    ZAKAZIVANJE_IZVESTAJ {
        bigint ZakazivanjeId PK
        varchar KodRezervacije
        varchar Status
        date DatumZakazivanja
        date DatumPrvogTermina
        int BrojUsluga
        numeric UkupnoRsd
        bool SaOsiguranjem
        int BrojIzmena
        date DatumOtkazivanja
        timestamptz PoslednjiDogadjajU
    }
    OBRADJENI_DOGADJAJ {
        uuid Id PK
        varchar Tip
        timestamptz ObradjenU
    }
```
