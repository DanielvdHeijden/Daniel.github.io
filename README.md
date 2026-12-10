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
├── api/                   ← ASP.NET Core API + xUnit-tests (opdrachten 3 en 4, zie api/README.md)
│   └── Dockerfile         ← API-image (+ target migrate: EF Core-migratiebundle)      ← opdracht 6
├── frontend/Dockerfile    ← web-image: React-build + Nginx                             ← opdracht 6
├── frontend/nginx/        ← Nginx-configuratie (SPA-fallback, /api → API)              ← opdracht 6
├── compose.yaml           ← lokaal: web + api + db (+ migrate)                         ← opdracht 6
├── .env.example           ← voorbeeld voor het lokale .env-bestand (zonder geheimen)    ← opdracht 6
├── .github/workflows/ci-cd.yml  ← tests + build → images → Azure                       ← opdracht 6
└── docs/AZURE_STAPPEN.md  ← Azure eenmalig inrichten en opnieuw publiceren             ← opdracht 6
```

De statische site in de hoofdmap blijft de portfolio die via GitHub Pages online staat. De React-app in `frontend/` is een uitbreiding daarop: die praat met de API en draait lokaal naast de backend.

## Opdracht 6: lokaal met Docker Compose en live op Azure

- **Live:** https://portfolio-web.delightfultree-f9ef08ca.francecentral.azurecontainerapps.io
- **Workflow:** tabblad *Actions* → **Portfolio CI en CD**

### Lokaal starten met Docker Compose

Nodig: **Docker Desktop** (gestart). Geen .NET, Node of SQL Server op je laptop nodig.

1. Kopieer `.env.example` naar `.env` en vul de wachtwoorden in. `.env` staat in `.gitignore`.

   ```powershell
   Copy-Item .env.example .env
   ```

2. Bouw en start alles (vanuit de hoofdmap van de repository):

   ```powershell
   docker compose up -d --build --wait
   ```

3. Open http://localhost:8080.

Wat er gebeurt bij `docker compose up`:

| Service | Image | Wat doet hij? |
|---|---|---|
| `db` | `mcr.microsoft.com/mssql/server:2022-latest` | SQL Server; data in het benoemde volume `portfolio-data`. Een healthcheck wacht tot SQL Server queries accepteert. |
| `migrate` | `api/Dockerfile`, target `migrate` | Voert de **EF Core-migratiebundle** uit (maakt `PortfolioDb` en alle tabellen aan) en stopt. Al toegepaste migraties slaat EF over. |
| `api` | `api/Dockerfile` | ASP.NET Core-API op poort 8080 in het Compose-netwerk. Start pas als `migrate` geslaagd is. Niet vanaf de laptop bereikbaar. |
| `web` | `frontend/Dockerfile` | Nginx met de React-**productiebuild**; stuurt `/api/` door naar `http://api:8080`. Alleen deze poort is gepubliceerd: `127.0.0.1:8080`. |

Handige commando's:

```powershell
docker compose ps
```

```powershell
docker compose logs api
```

```powershell
docker compose up -d --force-recreate --wait
```

```powershell
docker compose down
```

`--force-recreate` en `down` vervangen of verwijderen de containers, maar **niet** het volume: projecten,
blogposts en gebruikers blijven bestaan. Pas `docker compose down -v` verwijdert ook het volume (en dus alle data).

**Configuratie en geheimen.** Compose leest `.env` en vult `${MSSQL_SA_PASSWORD}` en de `SEED_*`-waarden in
`compose.yaml` in. De API krijgt ze als omgevingsvariabelen: `ConnectionStrings__PortfolioDb` (de dubbele
underscore wordt in .NET `ConnectionStrings:PortfolioDb`) en `Seed__Editor__Email` enz. In de repository
staan geen wachtwoorden.

**Migraties.** Lokaal doet de `migrate`-service dit automatisch. Handmatig vanaf je laptop kan ook
(de database is bereikbaar op `localhost,14333`), vanuit `api/`:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project PortfolioApi --connection "Server=localhost,14333;Database=PortfolioDb;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True"
```

**Testrollen.** De `DbSeeder` maakt bij het starten de rollen Gast, Editor en Admin aan, en een Editor- en
Admin-gebruiker als `SEED_EDITOR_*` en `SEED_ADMIN_*` in `.env` zijn ingevuld. Een Gast maak je via
**Registreren**.

### Publiceren op Azure

Eenmalig inrichten en de GitHub-instellingen staan stap voor stap in
[`docs/AZURE_STAPPEN.md`](docs/AZURE_STAPPEN.md). Daarna geldt: **opnieuw publiceren = pushen naar `main`**
(of *Actions → Portfolio CI en CD → Run workflow*). De workflow `.github/workflows/ci-cd.yml` heeft drie jobs:

| Job | Wat | Wanneer |
|---|---|---|
| `verify` | `dotnet test api/PortfolioApi.sln` en `npm ci` + `npm run build` | bij elke push en pull request |
| `publish` | `portfolio-api:<commit-sha>` en `portfolio-web:<commit-sha>` bouwen en naar Azure Container Registry pushen | na een geslaagde `verify`, alleen op `main` en als `AZURE_DEPLOY` = `true` |
| `deploy` | EF Core-migratiebundle op Azure SQL uitvoeren, daarna `az containerapp update --image` voor API en web | na `publish` |

Een mislukte test of build stopt `verify`, en dan worden `publish` en `deploy` overgeslagen: er komt nooit een
ongeteste versie online. Het testproject zit niet in de API-image (`api/.dockerignore`).

### Architectuur

```mermaid
flowchart LR
    subgraph Lokaal["Lokaal: Docker Compose-netwerk"]
        LB["Browser<br/>localhost:8080"] --> LW["web (container)<br/>Nginx + React-build"]
        LW -- "/api/ → http://api:8080" --> LA["api (container)<br/>ASP.NET Core"]
        LM["migrate (container, eenmalig)<br/>EF-migratiebundle"] --> LD
        LA -- "db,1433" --> LD["db (container)<br/>SQL Server"]
        LD --- LV[("volume<br/>portfolio-data")]
    end
    subgraph Azure
        AB["Browser"] -- "HTTPS" --> AW["portfolio-web (Container App)<br/>Nginx + React-build"]
        AW -- "/api/ → https://portfolio-api.&lt;domein&gt;" --> AA["portfolio-api (Container App)"]
        AA -- "TLS" --> AS[("Azure SQL Database<br/>PortfolioDb")]
        ACR[("Azure Container Registry")] -. "image pull" .-> AW
        ACR -. "image pull" .-> AA
    end
    GH["GitHub Actions"] -- "push images" --> ACR
    GH -- "migraties + update" --> AA
```

**Twee keuzes onderbouwd**

1. **De frontend bereikt de API via Nginx op hetzelfde adres (`/api/`).** De browser praat alleen met de
   web-container; Nginx stuurt `/api/` door naar de API. Voor de browser zijn website en API daardoor één
   origin: de cookie gaat vanzelf mee, er is geen CORS nodig en `SameSite=Lax` kan blijven. Dezelfde opzet
   werkt lokaal (`http://api:8080`) en in Azure; alleen de omgevingsvariabele `API_URL` verschilt.
   Azure for Students maakt een *express*-environment zonder intern netwerk tussen apps. Daarom heeft de API
   in Azure een eigen HTTPS-adres dat Nginx aanroept (`https://portfolio-api.<domein>`). Dat is een bewuste
   afweging: de API is daardoor ook direct bereikbaar, maar controleert zelf altijd login, rollen en het
   CSRF-token, en de database blijft afgeschermd. Lokaal is de API niet gepubliceerd.
2. **De gegevens staan buiten de applicatiecontainers.** Lokaal in het benoemde volume `portfolio-data`, in
   Azure in de beheerde dienst Azure SQL Database (past bij de bestaande EF Core-provider SqlServer). Containers
   zijn daardoor vervangbaar: een nieuwe versie start een nieuwe container, de data blijft. Ook de
   Data Protection-sleutels van de login-cookie staan in de database, zodat gebruikers na een publicatie
   ingelogd blijven.

### Beveiliging na publicatie

- **HTTPS.** Azure Container Apps levert HTTPS met certificaat op de publieke ingress en stuurt HTTP door naar HTTPS.
  Daarachter gaat het verkeer intern over HTTP; `ReverseProxy__TlsTerminatedByIngress=true` vertelt de API dat de
  browser wél HTTPS gebruikt.
- **Cookies.** `portfolio.auth` is `HttpOnly`, `SameSite=Lax` en `Secure` (`SecurePolicy.Always`; browsers staan
  dat ook toe op `http://localhost`). De antiforgery-cookie `portfolio.csrf` is `HttpOnly`, `SameSite=Strict` en
  `Secure` zodra het request via HTTPS binnenkomt.
- **CSRF.** Bij elke POST/PUT/DELETE van een ingelogde gebruiker eist `Auth/CsrfBescherming.cs` een geldig
  antiforgery-token in de header `X-CSRF-TOKEN` (anders **400**). React haalt dat token vlak voor iedere
  schrijfactie op bij `GET /api/security/csrf` (`frontend/src/api/client.js`). Het token vervangt de login- en
  rolcontrole niet: zonder login blijft het **401**, als Gast **403**.
- **Geheimen.** Lokaal in `.env` (niet in Git), in Azure als Container App-secrets (`secretref:`) en als GitHub-secret
  `DB_CONNECTION`. GitHub meldt zich bij Azure aan met OIDC (managed identity), dus zonder opgeslagen wachtwoord.

### Scenario-overzicht: controle op Azure

Uitgevoerd op de live site. Testgebruikers: `editor@example.com` en `admin@example.com` (wachtwoorden als
Container App-secret, niet in de repository); een Gast maak je via **Registreren**.

| # | Scenario | Verwacht |
|---|---|---|
| 1 | `/projecten` en `/blog` openen zonder account | lijsten uit Azure SQL |
| 2 | Een project- en een blogpostdetail openen en **verversen** (F5) | detail blijft zichtbaar (Nginx geeft `index.html`, React laadt de pagina) |
| 3 | `http://` in plaats van `https://` | doorgestuurd naar HTTPS (slotje in de browser) |
| 4 | Registreren met een nieuw account | "account aangemaakt met de rol Gast" |
| 5 | Inloggen als die Gast → `/account` → **Test beveiligde route** | 403; geen beheerknoppen zichtbaar |
| 6 | Uitloggen → **Test beveiligde route** | 401 |
| 7 | Inloggen als Editor: project toevoegen, wijzigen, verwijderen | 201 / 204 / 204, wijziging blijft na verversen |
| 8 | Inloggen als Admin: hetzelfde voor een blogpost | 201 / 204 / 204 |
| 9 | DevTools → Application → Cookies | `portfolio.auth` en `portfolio.csrf` met *HttpOnly* en *Secure* |
| 10 | DevTools → Network bij opslaan | eerst `GET /api/security/csrf`, daarna `POST` met header `X-CSRF-TOKEN` |

### Checklist bewijsstukken (volgorde van de opdracht)

1. **Compose:** screenshot van `docker compose ps` met `db`, `api` en `web` draaiend, en van één project vóór
   en na `docker compose up -d --force-recreate --wait` (zelfde item, zelfde id).
2. **Twee publicaties:** links naar twee groene runs van *Portfolio CI en CD* (tabblad Actions) met hun commits.
   In de tweede versie staat de gewijzigde footertekst; een vóór die update online aangemaakt project bestaat nog.
3. **Azure-controle:** het scenario-overzicht hierboven met enkele representatieve screenshots.
4. **Architectuurschema:** het schema en de twee keuzes hierboven.
5. **Repository:** Dockerfiles, `compose.yaml`, workflow en deze README; geen echte wachtwoorden of sleutels
   (`.env` staat in `.gitignore`, alleen `.env.example` is gecommit).

## Lokaal ontwikkelen zonder Docker

De manier uit opdracht 5 werkt nog steeds (met hot reload).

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
3. Daarna `createProject(waarden)`. `apiFetch` haalt eerst een CSRF-token op (`GET /api/security/csrf`) en stuurt dan `POST /api/projects` met JSON-body en de header `X-CSRF-TOKEN`. De browser stuurt de cookies `portfolio.auth` en `portfolio.csrf` mee. Na het inloggen controleert `CsrfBescherming` het token; ontbreekt het → **400**.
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

Zie de tabellen in [`api/README.md`](api/README.md). De frontend gebruikt `GET/POST/PUT/DELETE /api/projects`, `GET/POST/PUT/DELETE /api/blogposts`, `POST /api/auth/register`, `POST /api/auth/login?useCookies=true`, `POST /api/auth/logout` en `GET /api/auth/me`. De routes voor de huidige gebruiker en voor uitloggen bestonden al sinds opdracht 4. Sinds opdracht 6 haalt de frontend vóór elke schrijfactie een CSRF-token op bij `GET /api/security/csrf`.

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

## Cookie- en CSRF-instellingen

Zie **Beveiliging na publicatie** bij opdracht 6 hierboven: `Secure` staat nu altijd aan en de API controleert
een antiforgery-token bij schrijvende verzoeken.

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

Passed!  - Failed:     0, Passed:    81, Skipped:     0, Total:    81, Duration: 4 s - PortfolioApi.Tests.dll (net10.0)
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
