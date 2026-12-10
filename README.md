# Portfolio van Daniël van der Heijden

Mijn portfolio-website als **Single-Page Application** (React + Vite), gekoppeld aan mijn eigen **ASP.NET Core API** met **SQL Server** en **ASP.NET Core Identity**.

- **Naam:** Daniël van der Heijden
- **Studentnummer:** 24137375
- **Klas:** 4
- **Repository:** https://github.com/DanielvdHeijden/Daniel.github.io

## Inhoud van de repository

```
Daniel.github.io/
├── index.html, projecten.html, blog.html, contact.html, 404.html
├── css/, js/, img/, components/   ← statische portfolio-site (GitHub Pages)
├── frontend/              ← React-app (Vite, JavaScript, React Router)  ← opdracht 5
│   ├── vite.config.js     ← Vite-proxy: /api → http://localhost:5176
│   └── src/
│       ├── api/           ← alle fetch-aanroepen (client.js, projects.js, blogposts.js, auth.js)
│       ├── auth/          ← AuthProvider: aanmeldstatus voor de hele app
│       ├── components/    ← herbruikbare componenten (kaarten, formulieren, meldingen, header, …)
│       ├── hooks/         ← useApiData (ophalen + statussen), useFlashMelding
│       ├── pages/         ← één component per route
│       └── styles/        ← CSS van de oude site + app.css
└── api/                   ← ASP.NET Core API + xUnit-tests (opdrachten 3 en 4, zie api/README.md)
```

De statische site in de hoofdmap blijft de portfolio die via GitHub Pages online staat. De React-app in `frontend/` is een uitbreiding daarop: die praat met de API en draait lokaal naast de backend.

## Snel starten

Nodig: **.NET 10 SDK**, **SQL Server LocalDB** (komt mee met Visual Studio), **Node.js 22.12+** met npm.

### 1. SQL Server en database

De API gebruikt LocalDB met Windows-aanmelding, dus zonder wachtwoord:

```
Server=(localdb)\MSSQLLocalDB;Database=PortfolioDb;Trusted_Connection=True;TrustServerCertificate=True
```

Controleer dat LocalDB er is en maak de database aan met de migraties (vanuit `api/`):

```
sqllocaldb info
cd api
dotnet tool restore
dotnet tool run dotnet-ef database update --project PortfolioApi
```

Gebruik je een andere SQL Server met wachtwoord? Zet de connectionstring dan in user-secrets, niet in de repository (zie `api/README.md`).

### 2. Testrollen (Gast, Editor, Admin)

De rollen **Gast**, **Editor** en **Admin** maakt de `DbSeeder` zelf aan bij het starten van de API. Een Editor- en Admin-gebruiker maakt hij alleen aan als je ze **eenmalig lokaal** in user-secrets zet (vanuit `api/PortfolioApi`). Er staan dus geen wachtwoorden in de code:

```
dotnet user-secrets set "Seed:Editor:Email" "editor@example.com"
dotnet user-secrets set "Seed:Editor:Password" "<kies zelf een wachtwoord>"
dotnet user-secrets set "Seed:Admin:Email" "admin@example.com"
dotnet user-secrets set "Seed:Admin:Password" "<kies zelf een wachtwoord>"
```

Een **Gast** maak je in de React-app via **Registreren** (`/registreren`): ieder nieuw account krijgt automatisch de rol Gast.

### 3. API starten

```
cd api/PortfolioApi
dotnet run --launch-profile http
```

De API draait op http://localhost:5176. Swagger UI: http://localhost:5176/swagger.

### 4. React starten (tweede terminal)

```
cd frontend
npm install
npm run dev
```

Open http://localhost:5173. Laat de API tijdens het gebruik draaien.

## Hoe frontend, API en database lokaal samenwerken

```mermaid
flowchart LR
    B["Browser<br/>React-app op localhost:5173"] -- "fetch('/api/...')<br/>+ cookie portfolio.auth" --> V["Vite-devserver<br/>proxy /api"]
    V -- "http://localhost:5176/api/..." --> A["ASP.NET Core API"]
    A --> I["UseAuthentication<br/>Identity leest de cookie:<br/>wie is de gebruiker?"]
    I --> Z["UseAuthorization<br/>[Authorize(Policy = Schrijven)]:<br/>is de rol Editor of Admin?"]
    Z --> C["Controller → Service"]
    C -- "EF Core" --> D[("SQL Server LocalDB<br/>PortfolioDb")]
```

- **Eén origin dankzij de Vite-proxy.** React roept altijd een relatief pad aan, bijvoorbeeld `/api/projects`. De Vite-devserver (zie `frontend/vite.config.js`) stuurt alles onder `/api` door naar `http://localhost:5176`. Voor de browser komt alles van `localhost:5173`, dus de cookie gaat automatisch mee en CORS is lokaal niet nodig. (CORS met cookies staat in de API wel aan voor `http://localhost:5173`, mocht je de API zonder proxy aanroepen.)
- **Eén plek voor fetch.** Alle API-aanroepen staan in `frontend/src/api/`. `client.js` voegt `credentials: "include"` toe, zet JSON om en maakt van ieder foutantwoord (ProblemDetails) een `ApiError` met de statuscode en de fouten per veld. Componenten bevatten zelf geen `fetch`.
- **Aanmelden met een cookie, zonder wachtwoord of token in de frontend.** Inloggen gaat via `POST /api/auth/login?useCookies=true` (Identity-route `MapIdentityApi`). De API zet de **HttpOnly**-cookie `portfolio.auth`; JavaScript kan die niet lezen. React bewaart niets in `localStorage` of `sessionStorage`: het wachtwoord staat alleen tijdelijk in de state van het inlogformulier en gaat alleen in de body van het verzoek mee.
- **Na verversen.** `AuthProvider` vraagt bij het opstarten `GET /api/auth/me`. 200 geeft e-mail en rollen terug, 401 betekent "niet ingelogd".
- **Beheerknoppen zijn alleen interface.** React toont de knoppen en formulieren alleen aan Editor en Admin (`magSchrijven`), maar de API controleert bij iedere POST, PUT en DELETE zelf de rol. Antwoordt de API toch met 401 of 403 (bijv. verlopen cookie of gewijzigde rol), dan legt `utils/foutUitleg.js` uit wat dat betekent en vraagt React de aanmeldstatus opnieuw op.

### Eén GET-verzoek gevolgd: een project bekijken

1. De gebruiker klikt in `ProjectCard` op **Bekijk project** → React Router gaat naar `/projecten/6` (een frontendroute; er gaat geen pagina naar de server).
2. `ProjectPage` leest `projectId` met `useParams()` en roept `useApiData(signal => getProject(projectId, signal), [projectId])` aan.
3. `useApiData` zet de status op `loading` en roept `getProject` aan (`api/projects.js`) → `apiFetch("/projects/6")` → `GET /api/projects/6`.
4. De Vite-proxy stuurt het verzoek naar de API. `ProjectsController.GetById` vraagt via `ProjectService` en EF Core het project op in SQL Server.
5. De API antwoordt **200** met JSON (`{ id, titel, beschrijving, categorie, gitHubUrl, datum }`) of **404** met ProblemDetails.
6. `useApiData` zet de data in state en de status op `success` (of `notfound`); React rendert de titel, categorie, datum en beschrijving.
7. Klikt de bezoeker snel op een ander project, dan verandert `projectId`. De cleanup van het effect roept `controller.abort()` aan, zodat een laat antwoord van het vorige verzoek genegeerd wordt en altijd het gekozen project verschijnt.

In DevTools (Network) zie je dit als `GET /api/projects/6` met status 200 en het JSON-antwoord onder *Response*.

### Eén schrijfactie gevolgd: een project toevoegen

1. Een Editor vult in `ProjectNieuwPage` het `ProjectForm` in. De velden zijn gekoppeld aan state (`value` + `onChange`).
2. `onSubmit` controleert eerst zelf de verplichte velden. Bij fouten verschijnt een melding per veld en gaat de focus naar het eerste foute veld.
3. Daarna `createProject(waarden)` → `POST /api/projects` met JSON-body. De browser stuurt de cookie `portfolio.auth` mee.
4. **Identity herkent de gebruiker** in `app.UseAuthentication()` (`Program.cs`): de cookie-handler ontsleutelt de cookie en controleert de security stamp. Geen of ongeldige cookie → **401**.
5. **De API controleert de rol** in `app.UseAuthorization()` met `[Authorize(Policy = Policies.Schrijven)]` op `ProjectsController.Create`; de policy staat in `Program.cs` (`RequireRole(Editor, Admin)`). Een Gast → **403**.
6. `[ApiController]` valideert de body met de attributen in `ProjectCreateDto` → bij fouten **400** met per veld de melding. React zet die fouten bij het juiste veld (zo controleert de API de GitHub-URL).
7. `ProjectService.CreateAsync` slaat het project met EF Core op in SQL Server → **201 Created** met het nieuwe project.
8. React navigeert naar `/projecten/{id}` met de melding "Project toegevoegd". Na verversen haalt de detailpagina het project opnieuw uit de database.

## Routes

### React (frontend)

| Route | Pagina | Toegang |
|---|---|---|
| `/` | Home | iedereen |
| `/projecten` | overzicht met zoeken, filter op categorie en sorteren | iedereen |
| `/projecten/:projectId` | detail (+ Bewerken/Verwijderen voor Editor/Admin) | iedereen |
| `/projecten/nieuw`, `/projecten/:projectId/bewerken` | formulier | Editor/Admin |
| `/blog`, `/blog/:blogpostId` | overzicht en detail van blogposts | iedereen |
| `/blog/nieuw`, `/blog/:blogpostId/bewerken` | formulier | Editor/Admin |
| `/over-mij` | Who Am I | iedereen |
| `/contact` | contactformulier (demo) | iedereen |
| `/registreren`, `/inloggen` | account aanmaken / inloggen | iedereen |
| `/account` | aanmeldstatus, rol en een knop die een beveiligde route test | iedereen |
| `*` | 404: pagina niet gevonden | iedereen |

### API (backend)

Zie de tabellen in [`api/README.md`](api/README.md). De frontend gebruikt `GET/POST/PUT/DELETE /api/projects`, `GET/POST/PUT/DELETE /api/blogposts`, `POST /api/auth/register`, `POST /api/auth/login?useCookies=true`, `POST /api/auth/logout` en `GET /api/auth/me`. De routes voor de huidige gebruiker en voor uitloggen bestonden al sinds opdracht 4; de API hoefde voor deze opdracht niet te veranderen.

## Schermtoestanden en foutmeldingen

| Situatie | Wat de gebruiker ziet |
|---|---|
| Gegevens laden | "Projecten laden…" (`role="status"`) |
| Lege lijst | "Er zijn nog geen projecten." |
| API niet bereikbaar / 500 | foutmelding (`role="alert"`) + knop **Opnieuw proberen** |
| Onbekend id | "Er bestaat geen project met id …" |
| Onbekende React-route | 404-pagina |
| 400 | melding per veld, focus naar het eerste foute veld |
| 401 | "Je bent niet ingelogd (401) …" |
| 403 | "Geen toestemming (403). Je bent wel ingelogd, maar je rol mag dit niet …" |
| 409 | "Dit item is tussendoor door iemand anders gewijzigd of verwijderd …" |
| Geslaagde actie | groene melding, bijv. "Project toegevoegd en opgeslagen in de database." |
| Verwijderen | bevestigingsvenster (`<dialog>`) met **Annuleren** en **Ja, verwijderen** |

Op `/account` staat de knop **Test beveiligde route**. Die stuurt een leeg project naar `POST /api/projects`: zonder aanmelding geeft de API **401**, als Gast **403** en als Editor/Admin **400** (wel toegang, maar het lege project wordt afgekeurd, dus er wordt niets opgeslagen). Handig om in DevTools 401 en 403 te laten zien.

## Toegankelijkheid

- Semantische HTML: `header`, `nav`, `main`, `article`, `section`, `time`, `dl`, `dialog`.
- Ieder invoerveld heeft een `label`. Foutmeldingen zijn met `aria-describedby` en `aria-invalid` aan het veld gekoppeld.
- Statusmeldingen gebruiken `role="status"`, foutmeldingen `role="alert"`.
- Alles werkt met het toetsenbord: zichtbare focus, een "Naar de inhoud"-link en een bevestigingsvenster dat met Escape sluit.

## Cookie- en CSRF-instellingen voor een latere deployment

Lokaal is alles veilig genoeg, omdat de Vite-proxy frontend en API op dezelfde origin zet. Bij een deployment vragen deze punten aandacht:

- **Zelfde site houden als het kan.** Serveer de React-build (`npm run build` → `frontend/dist`) vanaf hetzelfde domein als de API (bijv. via `UseStaticFiles` + `MapFallbackToFile("index.html")`, of een reverse proxy die `/api` doorstuurt). Dan kunnen `SameSite=Lax` en een strikte CORS-instelling blijven.
- **`Secure` aanzetten.** Nu staat `Cookie.SecurePolicy = SameAsRequest`, omdat lokaal over http wordt gewerkt. In productie moet dit `Always` worden (alleen HTTPS), samen met HTTPS-redirect en HSTS.
- **Frontend en API op verschillende domeinen** (bijv. GitHub Pages + een aparte API-host) heeft `SameSite=None; Secure` nodig. Dan stuurt de browser de cookie ook mee bij verzoeken die een andere site start, en is de app wel kwetsbaar voor **CSRF**. Voeg dan antiforgery-tokens toe (`AddAntiforgery` + een header zoals `X-XSRF-TOKEN` die React meestuurt bij POST/PUT/DELETE) of controleer de `Origin`-header.
- **CORS.** `Cors:AllowedOrigins` alleen vullen met het echte productiedomein. Nooit `AllowAnyOrigin` samen met `AllowCredentials`.
- **Geen geheimen in de frontend.** Alles in `frontend/` komt leesbaar in de browser terecht. Connectionstrings en seedwachtwoorden horen in user-secrets of in de omgevingsvariabelen van de server.
- **Cookie-levensduur.** De standaard is 14 dagen met sliding expiration. Overweeg dit korter te maken. `SecurityStampValidator` staat op `TimeSpan.Zero`, zodat een rolwijziging direct geldt (maar dat kost iedere request een databasevraag).

## Uitvoer van `npm run build`

```
> frontend@0.0.0 build
> vite build

vite v8.4.2 building client environment for production...
transforming...
✓ 66 modules transformed.
rendering chunks...
computing gzip size...
dist/index.html                   0.48 kB │ gzip:  0.32 kB
dist/assets/index-C2zkjCrB.css   27.29 kB │ gzip:  5.40 kB
dist/assets/index-B3feHwhk.js   300.70 kB │ gzip: 92.65 kB

✓ built in 225ms
```

## Uitvoer van `dotnet test`

Vanuit `api/` (de bestaande backendtests slagen nog steeds):

```
Test run for ...\PortfolioApi.Tests\bin\Debug\net10.0\PortfolioApi.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:    75, Skipped:     0, Total:    75, Duration: 4 s - PortfolioApi.Tests.dll (net10.0)
```

## Scenario-overzicht voor de bewijsstukken

| # | Scenario | Verwacht |
|---|---|---|
| 1 | `/projecten` en `/blog` openen zonder account | lijst uit de API |
| 2 | Op een kaart klikken | detail met de juiste velden |
| 3 | `/projecten/9999` | "Er bestaat geen project met id 9999" |
| 4 | API stoppen en `/projecten` verversen | foutmelding + Opnieuw proberen |
| 5 | `/bestaat-niet` | React-404-pagina |
| 6 | `/registreren` met een zwak wachtwoord, daarna met een goed wachtwoord | melding per veld; daarna "account aangemaakt met de rol Gast" |
| 7 | Inloggen → verversen → header toont nog e-mail + rol → Uitloggen | `GET /api/auth/me` 200, daarna 401 |
| 8 | `/account` → Test beveiligde route, niet ingelogd en als Gast | 401 en 403 met uitleg |
| 9 | Als Editor project toevoegen, wijzigen, verwijderen; verversen | 201 / 204 / 204, wijziging blijft na verversen |
| 10 | Als Admin hetzelfde voor een blogpost | 201 / 204 / 204 |
| 11 | Formulier leeg versturen, en een ongeldige GitHub-URL | fout per veld (eerst React, daarna de API met 400) |

---

## Opdracht 1: verzoeken van de statische site (statische site in de hoofdmap)

Stap 1: De bezoeker opent een pagina of klikt op een navigatielink.
Stap 2: De browser stuurt een HTTP GET-request naar de webserver voor het HTML-bestand.
Stap 3: De server retourneert het bestand, normaal met status 200 OK.
Stap 4: De browser leest de HTML en vraagt CSS, JavaScript en afbeeldingen op via aanvullende requests.
Stap 5: Als je JavaScript de header en footer met fetch() inlaadt, ontstaan daarvoor aparte requests. De ontvangen HTML wordt aan de pagina toegevoegd.
Stap 6: De browser verwerkt de bestanden en toont de opgemaakte pagina. Bij een ontbrekend bestand kan de server 404 Not Found retourneren.

Scenario 1: Een recruiter bekijkt de site op een laptop en wil snel mijn ervaring, vaardigheden en projecten beoordelen.
Scenario 2: Een medestudent bezoekt de site op een telefoon en wil lezen wat ik maak en leer.

| Ontwerpkeuze | Scenario | Onderbouwing |
|---|---|---|
| Dezelfde navigatie op iedere pagina | 1 en 2 | Bezoekers kunnen steeds op dezelfde plek wisselen tussen mijn profiel, projecten en blog. In React is dit de `Layout`-component met `Header`. |
| Meerdere kolommen op desktop, één kolom op kleinere schermen | 2 | Tekst en projectblokken komen onder elkaar te staan, zodat de inhoud op een telefoon leesbaar blijft. Dit is toegepast met CSS Grid en media queries. |
| Vaste opbouw van projecten met titel, beschrijving, categorie en datum | 1 | Een recruiter kan projecten snel vergelijken. In React is dit de `ProjectCard`-component. |
