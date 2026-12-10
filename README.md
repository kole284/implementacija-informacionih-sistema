# Klinika Vračar – zakazivanje custom paketa (IIS, varijanta C)

Projektni zadatak 3 („Podrška lekarskim pregledima“), Tim 2 „Paketi usluga“, Član 2: **zakazivanje custom paketa**. Korisnik sam bira usluge, lekare i termine.

Implementirana je **varijanta C**: dva odvojena servisa, svaki sa svojom bazom. Create je asinhron preko Redis Streams queue-a i worker-a. Događaji se do A2 prenose preko outbox-a i Redis Streams-a.

| Deo | Tehnologija | Port |
|---|---|---|
| A1 frontend (pacijent + administracija šifarnika) | React 19, TanStack Router, Tailwind v4, Vite | 3000 |
| A1 backend (API + worker + outbox publisher) | .NET 10, EF Core, FluentValidation | 5152 |
| A2 frontend (portal izveštaja) | React 19, TanStack Router, Vite | 3001 |
| A2 backend (consumer događaja + izveštaj + SSE) | .NET 10, EF Core | 5252 |
| Baza A1 / baza A2 | PostgreSQL 17 | 5432 / 5433 |
| Keš + message queue | Redis 8 (Streams) | 6379 |

## Preduslovi

- Docker (sa `docker compose`)
- .NET SDK 10
- Node.js 22+

## Pokretanje

Svaka komanda ide u svom terminalu, iz korena repozitorijuma.

1. Infrastruktura (dve baze i Redis):

   ```bash
   docker compose up -d
   ```

2. A1 backend. U Development okruženju sam primenjuje migracije, puni šifarnike i pravi smene lekara za narednih 60 dana:

   ```bash
   dotnet run --project a1-backend/KlinikaA1.Api
   ```

3. A2 backend. Primenjuje svoje migracije i pretplaćuje se na `zakazivanja:dogadjaji`:

   ```bash
   dotnet run --project a2-backend/KlinikaA2.Api
   ```

4. A1 frontend, na <http://localhost:3000>:

   ```bash
   npm --prefix a1-frontend install && npm --prefix a1-frontend run dev
   ```

5. A2 portal, na <http://localhost:3001>:

   ```bash
   npm --prefix a2-frontend install && npm --prefix a2-frontend run dev
   ```

API A1 ima interaktivnu dokumentaciju (Scalar) na <http://localhost:5152/scalar>.

Pri prvom pokretanju na praznoj bazi oba backenda u logu ispišu `fail: … Failed executing DbCommand` za upit nad `__EFMigrationsHistory`. To je očekivano: EF Core prvo proverava istoriju migracija, koja još ne postoji, pa je napravi i primeni migracije.

## Demo za odbranu

1. **Search:** na <http://localhost:3000> se vide samo aktivne usluge i slobodni termini.
2. **Create:** „Zakaži paket“, zatim 2–6 usluga, lekar i termin za svaku, pa podaci pacijenta (email se unosi dva puta), valuta i opcioni promo-kod.
   - API odmah vraća **202** sa kodom rezervacije i statusom *U obradi*.
   - Worker proverava pravila i upisuje rezultat *Potvrđeno* ili *Odbijeno*.
3. **Read:** „Moje zakazivanje“ se otvara preko koda i email adrese. Dok je status *U obradi*, stranica sama proverava ishod. Potvrđeno zakazivanje ima QR kod koji vodi na ovu stranicu.
4. **Update / Cancel:** dozvoljeni najkasnije 24 h pre prve stavke. Otkazivanje poništava promo-kod generisan uz to zakazivanje.
5. **A2:** portal se osveži sam, preko SSE, u roku od nekoliko sekundi posle Create, Update i Cancel u A1.
6. **Šifarnici:** „Administracija“ traži prijavu (razvojni nalog `admin` / `vracar-admin-2026`). Zatim nudi CRU i promenu statusa (*U obradi* → *Aktivan* ↔ *Pasivan*) za Lekar, Raspored rada, Cenovnik usluga, Osiguravajuća kuća, Valuta i Usluga.

Korisno za demonstraciju asinhronosti: ugasi A2 backend, napravi zakazivanje u A1, pa ponovo pokreni A2. Consumer group nastavlja od poslednjeg nepotvrđenog događaja, pa nijedan događaj se ne gubi.

## Struktura

```
a1-backend/   Domain · DataAccess (EF, migracije, početni podaci) · Services(.Interfaces) · Api (kontroleri, worker, outbox)
a1-frontend/  SPA za pacijente i administraciju šifarnika
a2-backend/   consumer događaja, model izveštaja, REST + SSE
a2-frontend/  portal izveštaja (linijski grafikon + tabela)
docs/         modeli podataka A1 i A2, slučajevi korišćenja, UML dijagrami (draw.io + PNG)
```

## Dokumentacija

- [Model podataka A1](docs/model-a1.md): šifarnici, zakazivanje, poslovna pravila, statusi, outbox, keš
- [Model podataka A2](docs/model-a2.md): read model, idempotentnost, izveštaj, SSE
- [Priprema za odbranu](docs/odbrana.md): demonstracija, pitanja i odgovori, ograničenja
- [Slučajevi korišćenja](docs/slucajevi-koriscenja.md)
- [UML dijagrami](docs/dijagrami/): klase, sekvenca kreiranja, prelazi stanja

## Napomena o konfiguraciji

Lozinka `iis_dev_pass` u `docker-compose.yml` i `appsettings.json` važi samo za lokalne razvojne kontejnere.

Administratorski nalog je u sekciji `Admin` konfiguracije. Lozinka se čuva samo kao heš (ASP.NET `PasswordHasher`, PBKDF2). Razvojni heš je u `appsettings.Development.json`. U `appsettings.json` je heš prazan, pa je bez podešavanja prijava zatvorena. Novi heš se dobija ovako:

```bash
dotnet run --project a1-backend/KlinikaA1.Api -- --hes-lozinke "nova lozinka"
```

U produkciji se heš zadaje promenljivom okruženja `Admin__LozinkaHes`, a ne u fajlu.

A1 admin deo i A2 portal imaju link jedan ka drugom. Podrazumevane adrese su lokalne; za drugo okruženje se zadaju pri buildu: `VITE_A2_URL` u `a1-frontend` i `VITE_A1_ADMIN_URL` u `a2-frontend`.
