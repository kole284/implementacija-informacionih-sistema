# Priprema za odbranu

Projektni zadatak 3, Tim 2 „Paketi usluga“, Član 2: custom paket. Varijanta C (A1 + queue + worker + A2).

Dokument ima tri dela:

1. redosled demonstracije (oko 5 minuta);
2. verovatna pitanja sa kratkim odgovorima i mestom u kodu;
3. poznata ograničenja, da ih kažeš pre nego što te pitaju.

---

## 1. Demonstracija (5 minuta)

Pre odbrane: `docker compose up -d`, oba backenda, oba frontenda. Otvori četiri taba: A1 početna (3000), A2 portal (3001), terminal sa logom A1 backenda i Redis CLI (`docker exec -it iis-redis redis-cli`).

| # | Šta radiš | Šta pokazuješ | Šta kažeš |
|---|---|---|---|
| 1 | A2 portal ostaviš otvoren sa strane | Indikator „Veza“ pulsira | „A2 je pretplaćen na događaje iz A1 i osvežava se sam, preko SSE.“ |
| 2 | A1 → „Zakaži paket“, izabereš 3 usluge sa terminima | Vremenska linija sa pauzama, iznos raste | „Ovo je Search: ponuda i slobodni termini dolaze iz Redis keša.“ |
| 3 | Unos pacijenta, osiguranje, EUR, potvrda | Odmah se otvara karta sa statusom **U obradi** | „API vraća 202 Accepted i stavlja zahtev na Redis Stream, a ne upisuje u bazu.“ |
| 4 | Pogledaš log backenda | `Zakazivanje … AKTIVNO` | „Worker je preuzeo poruku, proverio pravila pod bravom i upisao zakazivanje.“ |
| 5 | Karta prelazi u **Aktivno** | QR, obračun u EUR, novi promo-kod | „Kurs je sa NBS (kurs.resenje.org), keširan do kraja dana.“ |
| 6 | Pogledaš A2 portal | Brojevi i grafikon su se pomerili bez osvežavanja | „Outbox → stream događaja → A2 consumer → SSE.“ |
| 7 | Izmena: promeniš jedan termin | Novi obračun | „Update je sinhron, isti validator kao kod Create.“ |
| 8 | Otkazivanje | Status Otkazano, A2 crvena linija raste | „Generisani promo-kod postaje nevažeći.“ |
| 9 | Zakažeš paket sa samo 1 uslugom ili termin sutra pre podne (manje od 24 h) | Status **Odbijeno** sa razlogom | „Pravila proverava worker; odbijeno zakazivanje se čuva radi istorije.“ |
| 10 | `/admin` → preusmerava na prijavu → `admin` / `vracar-admin-2026` | Šifarnici, pasivizacija | „Šifarnici traže ulogu Admin, a kolačić je HttpOnly.“ |

Rezervni korak, ako ostane vremena: u Redis CLI pokaži stream-ove.

```
XLEN zakazivanja:zahtevi
XINFO GROUPS zakazivanja:dogadjaji
```

Vidi se da A2 ima sopstvenu grupu (`a2-izvestaji`) i da nema nepotvrđenih poruka (`pending 0`).

---

## 2. Pitanja i odgovori

### Arhitektura

**Zašto varijanta C i šta ona tačno znači kod tebe?**
Create ne upisuje odmah, nego ide preko reda. API prihvati zahtev, vrati `202 Accepted` sa kodom rezervacije i stavi poruku na Redis Stream `zakazivanja:zahtevi`. Worker (`BackgroundService` u istom procesu) čita poruku, proverava pravila i upisuje zakazivanje kao Aktivno ili Odbijeno. A2 je poseban servis sa posebnom bazom i saznaje za promene samo preko događaja.
→ `ZakazivanjeServis.Prihvati`, `Pozadinski/ZakazivanjeWorker.cs`, `ObradaZahtevaServis.Obradi`

**Zašto Redis Streams, a ne Pub/Sub?**
Pub/Sub ne čuva poruke: ako worker u tom trenutku ne sluša, poruka je izgubljena. Stream čuva poruke, a consumer grupa pamti dokle je ko stigao. Poruka je „pending“ dok je worker ne potvrdi sa `XACK`. Ako worker padne usred obrade, po restartu prvo čita svoje pending poruke (pozicija `"0"`), pa tek onda nove (`">"`).

**Kako klijent sazna ishod ako je odgovor 202?**
Uz poruku se u Redis upiše oznaka `zakazivanje:uobradi:{kod}` (TTL 1 dan). GET za taj kod vraća status `UObradi` dok worker ne upiše zakazivanje. Frontend ponavlja upit na 1,5 s dok status ne postane Aktivno ili Odbijeno.
→ `ZakazivanjeServis.Procitaj`, `moje-zakazivanje.tsx` (`setTimeout(ucitaj, 1500)`)

**Šta ako ista poruka stigne dvaput?**
Obrada je idempotentna. Worker prvo proveri da li u bazi već postoji zakazivanje sa tim kodom rezervacije; ako postoji, ne radi ništa i potvrdi poruku. To se dešava kad worker upiše u bazu, pa padne pre `XACK`.
→ prvi red u `ObradaZahtevaServis.Obradi`

**Šta je „poison message“ i kako je rešavaš?**
To je poruka koja nikad neće uspeti, na primer zbog neispravnog JSON-a. Kad bi ostala pending, blokirala bi sve iza sebe. Neispravna poruka odmah ide u dead-letter stream `zakazivanja:zahtevi:dlq`. Poruka koja ne uspe 5 puta zaredom (npr. baza ne radi) ide tamo nakon petog pokušaja.
→ `ZakazivanjeWorker.ObradiJednu`, `UDeadLetter`

**Kako razlikuješ „pravilo nije ispunjeno“ od „sistem trenutno ne radi“?**
Prekršeno pravilo baca `DomainException`, pa zakazivanje postaje Odbijeno sa razlogom. Pad kurs-servisa ili baze je druga vrsta greške: poruka se ne potvrđuje i pokušava se ponovo. Korisnik ne treba da dobije „odbijeno“ samo zato što NBS servis nije odgovorio.
→ komentar iznad `kurs.SrednjiKurs` u `ProveriIAktiviraj`

### Konkurentnost

**Šta ako dva pacijenta u istom trenutku uzmu isti termin kod istog lekara?**
Provera „da li je slobodno“ i upis nisu atomični. Zato i Create (u workeru) i Update (u API-ju) na početku transakcije uzmu Postgres advisory bravu `pg_advisory_xact_lock(4242001)`. Druga transakcija čeka dok prva ne završi, pa vidi već zauzet termin i dobija Odbijeno („termin je u međuvremenu zauzet“). Brava se sama oslobađa na commit ili rollback.
→ `ZakljucavanjeTermina` na dnu `ObradaZahtevaServis.cs`

*Dodatno pitanje: zašto ne `SERIALIZABLE`?* Mogao bih, ali onda bih morao da hvatam greške serijalizacije i ponavljam transakciju. Jedna brava je jednostavnija i dovoljna za obim jedne klinike. Cena je to što se sva zauzimanja termina obrađuju jedno po jedno.

**Kada dobijaš 409?**
`Zakazivanje.Verzija` je mapirana na Postgres sistemsku kolonu `xmin` kao row version. Ako je zakazivanje izmenjeno između čitanja i upisa (npr. otkazivanje i izmena u isto vreme iz dva taba), EF baca `DbUpdateConcurrencyException`, a globalni handler ga pretvara u 409 „Konflikt izmena“.
→ `ZakazivanjeKonfiguracija.cs` (`IsRowVersion`), `GlobalniHandlerGresaka.cs`

**Zašto i brava i `xmin`?**
Ne štite isto. Brava čuva *termine*, odnosno da dva različita zakazivanja ne zauzmu isti slot. `xmin` čuva *jedan red zakazivanja* od dve istovremene izmene. Otkazivanje ne uzima bravu jer ne zauzima termin, pa ga od sudara sa izmenom čuva `xmin`.

### Outbox i A2

**Zašto outbox, a ne direktan `XADD` posle `SaveChanges`?**
Problem je dvostruki upis. Ako upišem u bazu i proces padne pre objave, A2 nikad ne sazna za zakazivanje. Ako prvo objavim pa upis ne uspe, A2 broji nešto čega nema. Zato se događaj upisuje u tabelu `Outbox` u **istoj transakciji** kao promena. Poseban proces (`OutboxPublisher`) svake sekunde čita neobjavljene događaje redom, objavljuje ih i obeležava kao objavljene.
→ `Pozadinski/OutboxPublisher.cs`, `OutboxFabrika.Napravi`

**Koju garanciju isporuke imaš?**
„Bar jednom“ (at-least-once). Publisher može da padne posle `XADD`, a pre upisa `ObjavljenoU`, pa se isti događaj objavi dvaput. Zato svaki događaj ima svoj `Guid`, a A2 u tabeli `ObradjeniDogadjaji` pamti koje je već primenio i duplikate preskače. To je u praksi „tačno jednom“ *po efektu*.
→ `a2-backend/…/Dogadjaji/ObradaDogadjaja.cs`

**Šta ako događaji stignu van redosleda?**
A2 pamti `PoslednjiDogadjajU` po zakazivanju. Događaj stariji od poslednjeg primenjenog se beleži kao obrađen, ali ne menja podatke.

**Zašto A2 ima svoju bazu?**
Da izveštaji ne opterećuju bazu za zakazivanje i da A2 radi i kad je A1 nedostupan. A2 čuva denormalizovan read model: jedan red po zakazivanju, sa datumima, statusom i iznosom, spreman za `GROUP BY` po danu. To je CQRS: piše se u A1, čita se iz A2.

**Kako A2 portal zna da treba da se osveži?**
Consumer posle svake serije događaja javi `ObavestenjaIzvestaja.Objavi()`. Svaki otvoren portal drži SSE konekciju na `/api/izvestaji/osvezavanja` i ima svoj `Channel` kapaciteta 1 (`DropOldest`), jer je bitan samo poslednji signal. Na signal frontend ponovo učita izveštaj.
→ `ObavestenjaIzvestaja.cs`, `a2-frontend/src/osvezavanja.ts`

*Zašto SSE, a ne WebSocket?* Komunikacija je jednosmerna (server → klijent), SSE radi preko običnog HTTP-a i `EventSource` sam ponovo uspostavlja vezu.

**Kad se A2 prvi put pokrene, da li vidi stare podatke?**
Da. Consumer grupa se pravi sa pozicijom `"0"`, pa pročita ceo stream od početka.

### Keš

**Šta keširaš i kako ga poništavaš?**
Cache-aside preko `ICacheService.ProcitajIliUcitaj`: pročitaj iz Redisa, a ako nema, učitaj iz baze i upiši.

| Ključ | Šta | TTL | Briše se kad |
|---|---|---|---|
| `sifarnik:{naziv}:aktivni` | aktivni šifarnici (padajući meniji) | 1 h | bilo koja izmena tog ili zavisnog šifarnika |
| `sifarnik:ponuda:usluge` | ponuda sa cenama | 1 h | izmena usluga, lekara ili cenovnika |
| `termini:{usluga}:{datum}` | slobodni termini | 1 min | svako zakazivanje, izmena, otkazivanje, izmena šifarnika |
| `kurs:{valuta}:{datum}` | srednji kurs NBS | 24 h | ključ sadrži datum, pa sutra je drugi ključ |

Keš se briše **posle** uspešnog commit-a. Ako bi se brisao pre, neki drugi zahtev bi mogao da napuni keš starim podacima pre nego što se upis završi. TTL je zaštitna mreža ako brisanje nekad promaši.
→ `SifarnikServis.Sacuvaj`, kraj `ObradaZahtevaServis.Obradi`

**Zašto `SCAN`, a ne `KEYS`, za brisanje po prefiksu?**
`KEYS` blokira Redis dok ne prođe sve ključeve. `SCAN` ide u delovima (`server.KeysAsync` u StackExchange.Redis koristi `SCAN`).
→ `RedisCacheService.ObrisiPoPrefiksu`

**Zašto termini imaju TTL samo 1 minut?**
Menjaju se sa svakim zakazivanjem. Keš i inače briše svako zauzimanje, ali i kad bi to promašilo, stari termin bi se video najviše minut. Čak i tada worker proverava slobodan termin pod bravom, pa netačan keš ne može da napravi dvostruko zakazivanje, samo odbijen zahtev.

### Poslovna pravila i domen

**Koja su pravila custom paketa?** Sva su u `PoslovnaPravila.cs` i proverava ih `ProveraTermina.ProveriStavke`:
- 2 do 6 usluga u paketu;
- prvi termin najranije 24 h, poslednji najkasnije 60 dana unapred;
- početak na pun petominutni interval;
- lekar mora da obavlja uslugu i da radi u toj smeni (raspored rada);
- između dve stavke istog paketa najmanje 15 min (pacijent prelazi iz ordinacije u ordinaciju);
- lekar ne sme biti zauzet drugim aktivnim zakazivanjem, a pacijent (po JMBG-u) ne sme imati drugi pregled u isto vreme;
- izmena i otkazivanje najkasnije 24 h pre prvog termina;
- promo-kod: 10 %, važi 90 dana, ne može da ga iskoristi isti pacijent kome je dodeljen.

**Gde su prelazi stanja i zašto tamo?**
U metodama entiteta `Zakazivanje`: `Aktiviraj`, `Odbij`, `Izmeni`, `Otkazi`. `Status` ima `private set`, pa ga niko spolja ne može postaviti mimo tih metoda. Svaka metoda proverava da li je prelaz dozvoljen iz trenutnog stanja, inače baca `DomainException` → 422. To je isti dijagram stanja kao u `docs/dijagrami/stanja-zakazivanje.png`.

**Zašto se cena čuva u stavci, a ne čita iz cenovnika?**
To je snapshot: cena u trenutku zakazivanja. Ako se cenovnik kasnije promeni, već zakazani paketi zadržavaju svoju cenu. Isto važi za kurs u `Obracun`. Pri izmeni se obračun radi ponovo, sa važećim cenovnikom i današnjim kursom.

**Kako se računa cena?**
Osnovica je zbir cena stavki. Od nje se oduzme pokriće osiguranja (procenat kuće), pa od ostatka promo popust. Ukupno u valuti je ukupno u RSD podeljeno srednjim kursom. → `KalkulatorCene.Izracunaj`

**Zašto se Odbijeno čuva u bazi?**
Da korisnik preko koda vidi *zašto* je odbijeno i da postoji istorija. Odbijeno zakazivanje nema stavke ni obračun, i ne šalje događaj u A2 jer izveštaj broji samo stvarne pakete.

### Greške i validacija

**Kako mapiraš greške na HTTP?** Jedan `IExceptionHandler` (`GlobalniHandlerGresaka`) pravi RFC 9457 `ProblemDetails`, pa kontroleri nemaju `try/catch`:

| Izuzetak | Status | Primer |
|---|---|---|
| FluentValidation | 400 | prazno ime, neispravan JMBG (kontrolna cifra), loš email |
| `NijePronadjenoException` | 404 | pogrešan kod ili email |
| `DomainException` | 422 | otkazivanje 10 h pre termina |
| `DbUpdateConcurrencyException` | 409 | dve istovremene izmene |
| `SpoljniServisNedostupanException` | 503 | NBS ne odgovara pri izmeni |
| (bez prijave) | 401 / 403 | šifarnik bez kolačića |
| rate limit | 429 | šesti pokušaj prijave u minuti |

**Razlika između 400 i 422?** 400 znači da je zahtev neispravan sam po sebi, bez gledanja u bazu (format, obavezna polja). 422 znači da je zahtev ispravan, ali ga stanje sistema ili poslovno pravilo ne dozvoljava.

**Zašto Read traži i kod i email?**
Pacijent nema nalog. Kod rezervacije je kao broj karte, a email je druga stvar koju samo on zna. Ako se jedno ne poklapa, odgovor je isti 404, pa se ne otkriva da li kod uopšte postoji.

### Prijava administratora

**Kako radi prijava?**
Cookie autentifikacija. `POST /api/prijava` proveri lozinku i izda kolačić `klinika.admin`: HttpOnly, SameSite=Lax, 8 h sa produžavanjem. Šifarnici imaju `[Authorize(Roles = "Admin")]`. Javni delovi (`/api/ponuda/*`, zakazivanje) ne traže prijavu.
→ `PrijavaController.cs`, `Program.cs`

**Gde je lozinka?**
Nigde u čistom obliku. U konfiguraciji je samo PBKDF2 heš (ASP.NET `PasswordHasher`). Heš se pravi komandom `dotnet run -- --hes-lozinke "…"`. U produkciji ide kroz promenljivu okruženja `Admin__LozinkaHes`. Prazan heš znači da je prijava zatvorena.

**Zašto kolačić, a ne JWT u `localStorage`?**
HttpOnly kolačić JavaScript ne može da pročita, pa ga XSS ne može ukrasti. Token u `localStorage` je dostupan svakom skriptu na strani. Za jednu aplikaciju na istom sajtu (3000 i 5152 su isti „site“) kolačić je jednostavniji i bezbedniji.

**A CSRF?**
`SameSite=Lax` znači da browser ne šalje kolačić uz POST/PUT/DELETE pokrenut sa tuđeg sajta. CORS dozvoljava samo poreklo frontenda sa `AllowCredentials`.

**Zašto ista poruka za pogrešno ime i pogrešnu lozinku?**
Da napadač ne može da otkrije koja korisnička imena postoje. Iz istog razloga se heš proverava uvek, i za nepostojeće ime, pa vreme odgovora ne odaje ništa.

**Šta sprečava pogađanje lozinke?** Rate limiter „prijava“: 5 pokušaja u minuti po IP adresi, posle toga 429.

**Šta ako neko ručno ukuca `/prijava?nazad=https://zli-sajt.rs`?**
Frontend prihvata `nazad` samo ako počinje sa `/admin`, inače ga ignoriše. Time se sprečava open redirect.

### Frontend

**Zašto TanStack Router?** Rute su fajlovi, a parametri i `search` su tipizovani. `beforeLoad` na `/admin` proveri prijavu pre nego što se strana iscrta i preusmeri na `/prijava`, pa nema treperenja zaštićenog sadržaja.

**Kako radi grafikon u A2?** Linijski grafikon po danima, sa nulama za dane bez zakazivanja (backend popuni ceo opseg), da linija ne „preskače“ dane. Može da se grupiše po danu zakazivanja ili po danu prvog termina (opterećenje klinike).

---

## 3. Poznata ograničenja (kaži ih sam)

- **Jedan worker.** Sva zauzimanja termina se serijalizuju jednom bravom. Za jednu kliniku je to dovoljno. Za više klinika ključ brave bi bio po lekaru ili po klinici, a moglo bi da radi više workera u istoj consumer grupi.
- **Šifarnici nemaju token konkurentnosti.** Ako dva admina istovremeno menjaju istu uslugu, važi poslednji upis. Rešenje je isto kao kod zakazivanja (`xmin`).
- **Brojač neuspeha u workeru je u memoriji.** Posle restarta kreće od nule, pa poruka može dobiti nekoliko pokušaja više. Bezbedno je jer je obrada idempotentna.
- **Admin nalog je jedan i u konfiguraciji.** Za više administratora trebala bi tabela korisnika (ili ASP.NET Identity), ali zadatak to ne traži.
- **Nema automatskih testova poslovnih pravila.** Pravila su provereni ručno i testom čiste instalacije. `ProveraTermina` je napisana tako da prima `sadaUtc` spolja, pa se lako testira.
- **Email se ne šalje.** Kod rezervacije i promo-kod korisnik vidi na ekranu.
