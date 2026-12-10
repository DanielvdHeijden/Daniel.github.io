# PortfolioApi

Backend voor mijn portfoliosite: CRUD voor **projecten** en **blogposts**, beveiligd met ASP.NET Core Identity en getest met xUnit.

## Gegevens student

- **Naam:** Daniël van der Heijden
- **Studentnummer:** 24137375
- **Klas:** 4
- **Repository:** https://github.com/DanielvdHeijden/Daniel.github.io

## Technische keuzes

- **.NET-versie:** .NET 10
- **API-stijl:** controllers
- **Codestructuur:** lagen
  - `Controllers/` – HTTP-afhandeling (routes en statuscodes)
  - `Services/` – applicatielogica en omzetting entiteit ↔ DTO
  - `Auth/` – rolnamen, autorisatieregels (policies) en het filter dat nieuwe gebruikers Gast maakt
  - `Data/` – `PortfolioDbContext` (EF Core + Identity) en `DbSeeder` (rollen en lokale testgebruikers)
  - `Migrations/` – EF Core-migraties (`InitialCreate`, `AddIdentity`)
  - `Models/` – entiteiten (`Project`, `Blogpost`)
  - `Dtos/` – invoer- en uitvoer-DTO's
- **Database:** SQL Server (lokaal LocalDB of de Docker-container `db`, online Azure SQL Database), aangemaakt met EF Core-**migraties**
- **Docker:** `Dockerfile` in deze map (zie de hoofd-README en `docs/AZURE_STAPPEN.md` voor Compose en Azure)
- **Authenticatie:** ASP.NET Core Identity met EF Core. Registreren en inloggen gaan via de standaardroutes van het framework (`MapIdentityApi`), inloggen met een HttpOnly-cookie (`portfolio.auth`)
- **Autorisatie:** rollen `Gast`, `Editor`, `Admin`; policy `Schrijven` = Editor **of** Admin
- **Tests:** xUnit-project `PortfolioApi.Tests` in dezelfde solution (`PortfolioApi.sln`)

## Projectstructuur

```
api/
├── PortfolioApi.sln
├── PortfolioApi/          ← de API
└── PortfolioApi.Tests/    ← xUnit-testproject (integratietests via HTTP)
```

## SQL Server configureren

De connectionstring staat in `PortfolioApi/appsettings.json` onder `ConnectionStrings:PortfolioDb`:

```
Server=(localdb)\MSSQLLocalDB;Database=PortfolioDb;Trusted_Connection=True;TrustServerCertificate=True
```

LocalDB wordt meegeïnstalleerd met Visual Studio. Er staat geen wachtwoord in: LocalDB gebruikt je Windows-account (`Trusted_Connection`).
Gebruik je een andere SQL Server met een wachtwoord, zet de connectionstring dan **niet** in de repository maar in user-secrets:

```
cd PortfolioApi
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:PortfolioDb" "<jouw connectionstring>"
```

## Database en Identity-migraties toepassen

Vanuit de map `api/`:

```
dotnet tool restore
dotnet tool run dotnet-ef database update --project PortfolioApi
```

Dit voert beide migraties uit:

- `InitialCreate` – tabellen `Projects` en `Blogposts`
- `AddIdentity` – de Identity-tabellen (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, …)
- `AddDataProtectionKeys` – tabel `DataProtectionKeys` met de sleutels die de login-cookie beschermen (opdracht 6)

De rollen zelf staan niet in een migratie: die maakt de seeder aan zodra de API start (zie hieronder).

## Starten

```
cd PortfolioApi
dotnet run
```

Swagger UI opent op http://localhost:5176/swagger.

**Inloggen in Swagger:** gebruik `POST /api/auth/login`, zet `useCookies` op `true` en vul in:
```json
{ "email": "jij@example.com", "password": "<jouw wachtwoord>" }
```
De browser bewaart daarna de cookie en Swagger stuurt hem bij elk volgend request automatisch mee.

## Rollen en gebruikers: de seeder

Bij het starten van de API draait `Data/DbSeeder.cs` (aangeroepen in `Program.cs` met `await DbSeeder.SeedAsync(app.Services)`):

1. **Rollen.** Voor `Gast`, `Editor` en `Admin` controleert de seeder met `RoleManager.RoleExistsAsync` of de rol al bestaat, en maakt hem anders aan met `RoleManager.CreateAsync(new IdentityRole(naam))`. Er wordt geen Id meegegeven: Identity maakt zelf een unieke Id (GUID) aan, en rollen worden altijd op naam opgezocht.
2. **Editor- en Admin-gebruiker (lokaal).** Als in user-secrets een e-mail en wachtwoord staan, maakt de seeder die gebruiker aan (als hij nog niet bestaat) en koppelt hem met `UserManager.AddToRoleAsync` aan de rol. Zonder user-secrets worden alleen de rollen aangemaakt.

De seeder controleert steeds eerst of iets al bestaat, dus je kunt de API zo vaak starten als je wilt.

### Lokaal een Editor en Admin beschikbaar maken

Er staan **geen** wachtwoorden in de repository. Zet ze eenmalig in user-secrets (vanuit `api/PortfolioApi`):

```
dotnet user-secrets init
dotnet user-secrets set "Seed:Editor:Email" "editor@example.com"
dotnet user-secrets set "Seed:Editor:Password" "<kies zelf een wachtwoord>"
dotnet user-secrets set "Seed:Admin:Email" "admin@example.com"
dotnet user-secrets set "Seed:Admin:Password" "<kies zelf een wachtwoord>"
```

Start daarna de API opnieuw: de seeder maakt beide gebruikers aan. Het wachtwoord moet minimaal 8 tekens hebben, met een hoofdletter, een kleine letter, een cijfer en een speciaal teken.

### Gewone gebruiker (Gast)

Registreer via Swagger of met `POST /api/auth/register` (route van het Identity framework):
```json
{ "email": "gast@example.com", "password": "<kies zelf een wachtwoord>" }
```
Het framework zelf geeft een nieuwe gebruiker geen rol. Daarom staat er een klein endpoint filter op de Identity-routes (`Auth/GastRolFilter.cs`) dat na een geslaagde registratie de rol **Gast** toekent. Via registratie kan niemand Editor of Admin worden: een meegestuurd rolveld wordt genegeerd.

### Opnieuw inloggen na een rolwijziging

Bij een rolwijziging wordt de *security stamp* van de gebruiker vernieuwd. De API controleert die stamp bij elk request, dus een oude cookie geeft daarna **401** en de gebruiker moet opnieuw inloggen om de nieuwe rol te krijgen.

**Uitbreiding:** een ingelogde Admin kan ook via de API een bestaande gebruiker Editor maken met `POST /api/admin/editors` en body `{ "email": "gast@example.com" }`.

## Endpoints, toegang en tests

**Publiek** = iedereen, ook zonder inloggen. **Editor/Admin** = ingelogd met de rol Editor of Admin; zonder aanmelding volgt **401**, als Gast **403**.

### Projecten (`/api/projects`) – testklasse `ProjectsTests`

| Methode | Route | Toegang | Verwachte resultaten | Tests |
|---|---|---|---|---|
| GET | `/api/projects` | Publiek | 200 | `GetAll_ZonderAanmelding_Geeft200MetProjecten` |
| GET | `/api/projects/{id}` | Publiek | 200, 404 | `GetById_BestaandId_Geeft200MetJuisteGegevens`, `GetById_OnbekendId_Geeft404` |
| POST | `/api/projects` | Editor/Admin | 201, 400, 401, 403 | `Create_AlsEditorOfAdmin_Geeft201EnSlaatProjectOp` (Editor + Admin), `Create_OngeldigeInvoer_Geeft400EnSlaatNietsOp`, `Create_ZonderAanmelding_Geeft401EnSlaatNietsOp`, `Create_AlsGast_Geeft403EnSlaatNietsOp` |
| PUT | `/api/projects/{id}` | Editor/Admin | 204, 400, 401, 403, 404 | `Update_AlsEditorOfAdmin_Geeft204EnWijzigtGegevens` (Editor + Admin), `Update_OngeldigeInvoer_Geeft400EnWijzigtNiets`, `Update_ZonderAanmelding_Geeft401EnWijzigtNiets`, `Update_AlsGast_Geeft403EnWijzigtNiets`, `Update_OnbekendId_Geeft404` |
| DELETE | `/api/projects/{id}` | Editor/Admin | 204, 401, 403, 404 | `Delete_AlsEditorOfAdmin_Geeft204EnVerwijdertProject` (Editor + Admin), `Delete_ZonderAanmelding_Geeft401EnProjectBlijftBestaan`, `Delete_AlsGast_Geeft403EnProjectBlijftBestaan`, `Delete_OnbekendId_Geeft404` |

### Blogposts (`/api/blogposts`) – testklasse `BlogpostsTests`

| Methode | Route | Toegang | Verwachte resultaten | Tests |
|---|---|---|---|---|
| GET | `/api/blogposts` | Publiek | 200 | `GetAll_ZonderAanmelding_Geeft200MetBlogposts` |
| GET | `/api/blogposts/{id}` | Publiek | 200, 404 | `GetById_BestaandId_Geeft200MetJuisteGegevens`, `GetById_OnbekendId_Geeft404` |
| POST | `/api/blogposts` | Editor/Admin | 201, 400, 401, 403 | `Create_AlsEditorOfAdmin_Geeft201EnSlaatBlogpostOp` (Editor + Admin), `Create_OngeldigeInvoer_Geeft400EnSlaatNietsOp`, `Create_ZonderAanmelding_Geeft401EnSlaatNietsOp`, `Create_AlsGast_Geeft403EnSlaatNietsOp` |
| PUT | `/api/blogposts/{id}` | Editor/Admin | 204, 400, 401, 403, 404 | `Update_AlsEditorOfAdmin_Geeft204EnWijzigtGegevens` (Editor + Admin), `Update_OngeldigeInvoer_Geeft400EnWijzigtNiets`, `Update_ZonderAanmelding_Geeft401EnWijzigtNiets`, `Update_AlsGast_Geeft403EnWijzigtNiets`, `Update_OnbekendId_Geeft404` |
| DELETE | `/api/blogposts/{id}` | Editor/Admin | 204, 401, 403, 404 | `Delete_AlsEditorOfAdmin_Geeft204EnVerwijdertBlogpost` (Editor + Admin), `Delete_ZonderAanmelding_Geeft401EnBlogpostBlijftBestaan`, `Delete_AlsGast_Geeft403EnBlogpostBlijftBestaan`, `Delete_OnbekendId_Geeft404` |

### Registratie, login en beheer – testklassen `AuthTests`, `AdminTests` en `SeederTests`

`register` en `login` zijn routes van het Identity framework (`MapIdentityApi`). `logout` en `me` zijn kleine eigen routes, omdat het framework die niet heeft.

| Methode | Route | Toegang | Verwachte resultaten | Tests |
|---|---|---|---|---|
| POST | `/api/auth/register` | Publiek | 200 (rol Gast), 400 | `Register_GeldigeGegevens_Geeft200EnRolGast`, `Register_MetRolInBody_KrijgtTochAlleenGast`, `Register_BestaandEmail_Geeft400EnRollenBlijvenGelijk`, `Register_ZwakWachtwoord_Geeft400EnMaaktGeenGebruiker`, `Register_OngeldigEmail_Geeft400` |
| POST | `/api/auth/login?useCookies=true` | Publiek | 200 + cookie, 401 | `Login_MetCookies_Geeft200EnHttpOnlyAuthCookie`, `Login_FoutWachtwoord_Geeft401ZonderCookie`, `Login_OnbekendeGebruiker_Geeft401`, `RegisterEnLogin_ViaHttp_GeeftToegangTotMeAlsGast` |
| POST | `/api/auth/logout` | Ingelogd | 204 | `Logout_NaLogin_Geeft204EnDaarnaGeenToegangMeer` |
| GET | `/api/auth/me` | Ingelogd | 200, 401 | `Me_ZonderAanmelding_Geeft401`, `RegisterEnLogin_ViaHttp_GeeftToegangTotMeAlsGast` |
| POST | `/api/admin/editors` | Admin | 200, 401, 403, 404 | `MaakEditor_AlsAdmin_Geeft200EnGastWordtEditor`, `MaakEditor_ZonderAanmelding_Geeft401`, `MaakEditor_ZonderAdminRol_Geeft403` (Gast + Editor), `MaakEditor_OnbekendeGebruiker_Geeft404`, `RolWijziging_OudeCookieWordtOngeldig_NaOpnieuwInloggenWelSchrijfrechten` |

### CSRF-bescherming – testklasse `CsrfTests`

Iedere POST/PUT/DELETE van een **ingelogde** gebruiker moet een antiforgery-token in de header `X-CSRF-TOKEN` meesturen (`Auth/CsrfBescherming.cs`). De testclient (`Infrastructure/CsrfTokenHandler.cs`) doet dat net als de React-app automatisch.

| Methode | Route | Toegang | Verwachte resultaten | Tests |
|---|---|---|---|---|
| GET | `/api/security/csrf` | Publiek | 200 + token + HttpOnly-cookie `portfolio.csrf` | `CsrfRoute_GeeftTokenEnHttpOnlyCookie` |
| POST/PUT/DELETE | alle schrijvende routes | Ingelogd | 400 zonder of met ongeldig token | `Schrijven_IngelogdZonderToken_Geeft400EnSlaatNietsOp`, `Schrijven_IngelogdMetOngeldigToken_Geeft400EnSlaatNietsOp`, `Schrijven_IngelogdMetGeldigToken_Geeft201`, `Logout_ZonderToken_Geeft400EnBlijftIngelogd`, `Lezen_ZonderToken_Geeft200` |

**Seeder** (`SeederTests`): `Opstarten_MaaktDeDrieRollenAan`, `SeederTweeKeerDraaien_MaaktGeenDubbeleRollenOfGebruikers`, `SeedGebruikerUitConfiguratie_KrijgtRolEnMagSchrijven` (Editor + Admin), `ZonderSeedInstellingen_WordtGeenGebruikerAangemaakt`.

## Foutafhandeling

Elke fout komt in hetzelfde formaat terug: **ProblemDetails** (`application/problem+json`, RFC 9457), met `status`, `title`, `detail` en een `traceId`. Een frontend hoeft dus maar één foutformaat af te handelen.

| Situatie | Status | Waar geregeld |
|---|---|---|
| Ongeldige invoer (verplicht veld leeg, geen datum, te lange titel, foute URL, kapotte JSON) | 400 met per veld de foutmelding | Validatie-attributen in `Dtos/` + `[ApiController]` |
| Niet aangemeld | 401 | Cookie-events in `Program.cs` + `UseStatusCodePages` |
| Aangemeld, maar geen Editor/Admin | 403 | Idem |
| Project of blogpost bestaat niet | 404 met bijv. *"Er bestaat geen project met id 5."* | Controllers (`ProjectNietGevonden` / `BlogpostNietGevonden`) |
| Item is tussendoor door iemand anders gewijzigd of verwijderd | 409 | `Errors/GlobalExceptionHandler.cs` |
| Onverwachte fout (bijv. database onbereikbaar) | 500, zonder stacktrace of databasedetails | `Errors/GlobalExceptionHandler.cs` (de echte fout wordt wel gelogd) |

De foutafhandeling is getest in `FoutafhandelingTests`.

## Tests uitvoeren

Vanuit de map `api/`:

```
dotnet test
```

Voor een coverage-rapport (Cobertura-XML in `PortfolioApi.Tests/TestResults/`):

```
dotnet test --collect:"XPlat Code Coverage"
```

### Hoe de tests werken

- **Echte HTTP en echte Identity.** `PortfolioApiFactory` (in `PortfolioApi.Tests/Infrastructure/`) start de API met `WebApplicationFactory<Program>`. Elke test stuurt echte HTTP-requests door dezelfde middleware, controllers, Identity- en autorisatieconfiguratie als de gewone API. Ingelogde tests loggen in via de echte Identity-route `POST /api/auth/login?useCookies=true` en gebruiken de cookie die daar terugkomt.
- **Geïsoleerde testdata.** Alleen de database wordt vervangen door een **SQLite in-memory database** per testklasse. De tests raken de LocalDB-database `PortfolioDb` dus nooit aan, en er is geen SQL Server nodig om ze te draaien.
- **Meer dan statuscodes.** Na een POST, PUT of DELETE lezen de tests de database direct uit om te controleren wat er echt met de gegevens is gebeurd. Bij geweigerde verzoeken (400, 401, 403) controleren ze juist dat er níéts is veranderd.
- **Arrange / Act / Assert.** Elke test is met commentaar in deze drie blokken verdeeld.
- **Geen vaste wachtwoorden.** Testgebruikers krijgen per run een willekeurig e-mailadres en wachtwoord.

### Coverage-onderbouwing

Alle tien CRUD-routes worden getest voor elke situatie die de route kan opleveren: toegestaan (Editor én Admin), niet aangemeld (401), aangemeld zonder rechten (403), ongeldige invoer (400) en onbekend id (404). Gemeten met coverlet:

- Controllers en services: **100 % line coverage**.
- Niet gedekt door de tests:
  - de door EF gegenereerde migratiebestanden. Die draaien in de tests niet, omdat de testdatabase met `EnsureCreated` wordt aangemaakt.

## Voorbereiding op de React-SPA

- De SPA meldt zich aan via `POST /api/auth/login?useCookies=true` en ontvangt de HttpOnly-cookie. Requests stuurt ze met `credentials: "include"`.
- CORS staat aan voor de origins in `appsettings.json` onder `Cors:AllowedOrigins` (standaard de Vite-devserver `http://localhost:5173`), mét cookies.
- Bij niet-aangemeld geeft de API **401** en bij geen rechten **403**, in plaats van een redirect naar een loginpagina.
