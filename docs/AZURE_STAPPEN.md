# Azure inrichten (eenmalig) en publiceren

Deze stappen richten de Azure-omgeving één keer in. Daarna publiceert de GitHub Actions-workflow
(`.github/workflows/ci-cd.yml`) elke nieuwe versie vanaf `main`.

```mermaid
flowchart LR
    Dev["git push naar main"] --> GA["GitHub Actions<br/>verify → publish → deploy"]
    GA -- "docker push<br/>portfolio-api:&lt;commit&gt;<br/>portfolio-web:&lt;commit&gt;" --> ACR[("Azure Container Registry")]
    GA -- "migratiebundle<br/>(tijdelijke firewallregel)" --> SQL
    GA -- "az containerapp update --image" --> CAE
    subgraph CAE["Container Apps-environment"]
        WEB["portfolio-web<br/>Nginx + React-build<br/>HTTPS-ingress"] -- "/api/ via https://portfolio-api.&lt;domein&gt;" --> API["portfolio-api<br/>ASP.NET Core<br/>HTTPS-ingress"]
    end
    ACR -. "image pull<br/>(registry-gegevens als secret)" .-> WEB
    ACR -. "image pull" .-> API
    API -- "TLS, poort 1433" --> SQL[("Azure SQL Database<br/>PortfolioDb (free offer)")]
    Browser["Browser"] -- "HTTPS" --> WEB
```

## Kosten

| Dienst | Keuze | Kosten |
|---|---|---|
| Azure SQL Database | serverless, **free offer** met *AutoPause* | gratis binnen de maandelijkse limiet; pauzeert bij overschrijding in plaats van te betalen |
| Container Apps | consumption, `min-replicas 0` | ruim binnen de gratis maandelijkse hoeveelheid |
| Container Registry | Basic | ± $5 per maand (van het studententegoed) |
| Log Analytics | standaard bij de environment | eerste 5 GB per maand gratis |

Controleer je tegoed in het Azure-portaal (*Cost Management*). Na de beoordeling ruim je alles op met
`az group delete -n "$RG"`.

## 1. Variabelen (Azure Cloud Shell, Bash)

> **Sneller:** `scripts/azure-inrichten.ps1` doet stap 2 t/m 7 in één keer vanaf je eigen laptop
> (na `az login` en `gh auth login`). Hieronder staan dezelfde stappen met de hand.

> **Let op, Azure for Students:** het abonnement staat alleen bepaalde regio's toe en maakt altijd een
> *express*-environment voor Container Apps. Daarin werken geen managed identity voor de registry,
> geen `allowInsecure` en geen intern netwerk tussen apps. Daarom: registry-gegevens meegeven bij het
> **aanmaken** van een app, en de API een eigen HTTPS-adres geven dat Nginx aanroept.

Open [Azure Cloud Shell](https://shell.azure.com) (Bash) met het studentenabonnement. Kies zelf unieke
namen voor de registry en de SQL-server (alleen kleine letters en cijfers voor de registry).

```bash
RG=rg-portfolio
LOC=francecentral           # Azure for Students staat alleen bepaalde regio's toe: az policy assignment list
ACR=acrportfoliodvdh         # wereldwijd uniek, alleen a-z en 0-9
SQL_SERVER=sql-portfolio-dvdh   # wereldwijd uniek
SQL_DB=PortfolioDb
SQL_ADMIN=portfolioadmin
CAE=cae-portfolio
API_APP=portfolio-api
WEB_APP=portfolio-web
GITHUB_REPO=DanielvdHeijden/Daniel.github.io

# Wachtwoorden: worden niet getoond en komen niet in je shell-geschiedenis.
read -rsp "SQL-wachtwoord: " SQL_PASSWORD; echo
read -rsp "Wachtwoord Admin-testgebruiker: " SEED_ADMIN_PASSWORD; echo
read -rsp "Wachtwoord Editor-testgebruiker: " SEED_EDITOR_PASSWORD; echo
SEED_ADMIN_EMAIL=admin@example.com
SEED_EDITOR_EMAIL=editor@example.com
```

> Cloud Shell onthoudt variabelen niet na het sluiten. Voer dit blok opnieuw uit als je later verdergaat.

## 2. Resource group en providers

```bash
az group create -n "$RG" -l "$LOC"
for p in Microsoft.App Microsoft.OperationalInsights Microsoft.ContainerRegistry Microsoft.Sql; do
  az provider register -n "$p" --wait
done
az extension add --name containerapp --upgrade
```

## 3. Container Registry

```bash
az acr create -g "$RG" -n "$ACR" --sku Basic

# De Container Apps halen images op met de admin-gegevens van de registry. Een managed identity
# hiervoor wordt in de 'express'-environment van Azure for Students niet ondersteund.
az acr update -n "$ACR" --admin-enabled true
ACR_USER=$(az acr credential show -n "$ACR" --query username -o tsv)
ACR_PASSWORD=$(az acr credential show -n "$ACR" --query "passwords[0].value" -o tsv)
```

## 4. Azure SQL Database (beheerde database bij de SqlServer-provider)

```bash
az sql server create -g "$RG" -n "$SQL_SERVER" -l "$LOC" \
  --admin-user "$SQL_ADMIN" --admin-password "$SQL_PASSWORD"

# Container Apps (Azure-diensten) mogen de server bereiken.
az sql server firewall-rule create -g "$RG" -s "$SQL_SERVER" -n AllowAzureServices \
  --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0

# Serverless database met de gratis maandlimiet; bij overschrijding pauzeren in plaats van betalen.
az sql db create -g "$RG" -s "$SQL_SERVER" -n "$SQL_DB" \
  --edition GeneralPurpose --compute-model Serverless --family Gen5 --capacity 2 \
  --use-free-limit true --free-limit-exhaustion-behavior AutoPause \
  --backup-storage-redundancy Local

DB_CONNECTION="Server=tcp:$SQL_SERVER.database.windows.net,1433;Database=$SQL_DB;User ID=$SQL_ADMIN;Password=$SQL_PASSWORD;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"
```

Lukt de free offer niet via de CLI, maak de database dan in het portaal aan
(*SQL databases → Create → "Apply offer"*), in dezelfde resource group en op dezelfde server.

## 5. Container Apps-environment en de twee apps

Beide apps starten eerst met een voorbeeldimage. De eerste workflowrun vervangt die door jouw images.

```bash
az containerapp env create -g "$RG" -n "$CAE" -l "$LOC"

# API: eigen HTTPS-adres (express kent geen intern netwerk tussen apps).
# De registry-gegevens moeten bij het aanmaken mee: achteraf toevoegen werkt in express niet.
az containerapp create -g "$RG" -n "$API_APP" --environment "$CAE" \
  --image mcr.microsoft.com/k8se/quickstart:latest \
  --ingress external --target-port 8080 \
  --registry-server "$ACR.azurecr.io" --registry-username "$ACR_USER" --registry-password "$ACR_PASSWORD" \
  --min-replicas 0 --max-replicas 1 \
  --secrets "db-connection=$DB_CONNECTION" \
            "seed-admin-password=$SEED_ADMIN_PASSWORD" \
            "seed-editor-password=$SEED_EDITOR_PASSWORD" \
  --env-vars "ConnectionStrings__PortfolioDb=secretref:db-connection" \
             "ReverseProxy__TlsTerminatedByIngress=true" \
             "Seed__Admin__Email=$SEED_ADMIN_EMAIL" \
             "Seed__Admin__Password=secretref:seed-admin-password" \
             "Seed__Editor__Email=$SEED_EDITOR_EMAIL" \
             "Seed__Editor__Password=secretref:seed-editor-password"

API_FQDN=$(az containerapp show -g "$RG" -n "$API_APP" --query properties.configuration.ingress.fqdn -o tsv)

# Web: publieke HTTPS-ingress (HTTP wordt automatisch naar HTTPS doorgestuurd).
az containerapp create -g "$RG" -n "$WEB_APP" --environment "$CAE" \
  --image mcr.microsoft.com/k8se/quickstart:latest \
  --ingress external --target-port 8080 \
  --registry-server "$ACR.azurecr.io" --registry-username "$ACR_USER" --registry-password "$ACR_PASSWORD" \
  --min-replicas 0 --max-replicas 1 \
  --env-vars "API_URL=https://$API_FQDN"

az containerapp show -g "$RG" -n "$WEB_APP" --query properties.configuration.ingress.fqdn -o tsv
```

De laatste regel toont het publieke adres (`https://portfolio-web.<...>.azurecontainerapps.io`).
Tot de eerste publicatie geeft de site een fout: de voorbeeldimage luistert niet op poort 8080.

## 6. GitHub Actions toegang geven tot Azure (zonder wachtwoord, via OIDC)

Een *managed identity* met een federated credential: GitHub krijgt alleen vanaf de branch `main`
van deze repository toegang, en er staat nergens een wachtwoord of sleutel.

```bash
az identity create -g "$RG" -n id-github-portfolio
CLIENT_ID=$(az identity show -g "$RG" -n id-github-portfolio --query clientId -o tsv)
PRINCIPAL_ID=$(az identity show -g "$RG" -n id-github-portfolio --query principalId -o tsv)

az identity federated-credential create -g "$RG" --identity-name id-github-portfolio -n github-main \
  --issuer https://token.actions.githubusercontent.com \
  --subject "repo:$GITHUB_REPO:ref:refs/heads/main" \
  --audiences api://AzureADTokenExchange

# Rechten: apps bijwerken + firewallregel zetten (Contributor op de resource group) en images pushen.
az role assignment create --assignee-object-id "$PRINCIPAL_ID" --assignee-principal-type ServicePrincipal \
  --role Contributor --scope "$(az group show -n "$RG" --query id -o tsv)"
az role assignment create --assignee-object-id "$PRINCIPAL_ID" --assignee-principal-type ServicePrincipal \
  --role AcrPush --scope "$(az acr show -n "$ACR" --query id -o tsv)"

# Deze waarden heb je nodig in stap 7:
echo "AZURE_CLIENT_ID=$CLIENT_ID"
echo "AZURE_TENANT_ID=$(az account show --query tenantId -o tsv)"
echo "AZURE_SUBSCRIPTION_ID=$(az account show --query id -o tsv)"
```

## 7. Variabelen en secret in GitHub

GitHub → repository → *Settings → Secrets and variables → Actions*.

**Variables** (geen geheimen):

| Naam | Waarde |
|---|---|
| `AZURE_CLIENT_ID` | uit stap 6 |
| `AZURE_TENANT_ID` | uit stap 6 |
| `AZURE_SUBSCRIPTION_ID` | uit stap 6 |
| `AZURE_RESOURCE_GROUP` | `rg-portfolio` |
| `ACR_NAME` | de naam van je registry, bijv. `acrportfoliodvdh` |
| `SQL_SERVER` | de naam van je SQL-server, bijv. `sql-portfolio-dvdh` |
| `API_APP` | `portfolio-api` |
| `WEB_APP` | `portfolio-web` |
| `AZURE_DEPLOY` | `true` (zonder deze variabele draait alleen `verify`) |

**Secret**:

| Naam | Waarde |
|---|---|
| `DB_CONNECTION` | de waarde van `$DB_CONNECTION` uit stap 4 (`echo "$DB_CONNECTION"` in Cloud Shell, daarna kopiëren) |

## 8. Eerste publicatie

Push naar `main`, of start de workflow handmatig: *Actions → Portfolio CI en CD → Run workflow*.

1. `verify` voert `dotnet test` en `npm run build` uit.
2. `publish` bouwt `portfolio-api:<commit>` en `portfolio-web:<commit>` en pusht ze naar de registry.
3. `deploy` past de EF Core-migraties toe op Azure SQL (de runner krijgt daarvoor tijdelijk een
   firewallregel) en zet de nieuwe imageadressen op de twee Container Apps.

Onderaan de run (*Summary*) staat het live adres met de commit.

### Migraties eventueel handmatig

De workflow past de migraties automatisch toe. Handmatig kan ook, vanaf je laptop (vanuit `api/`),
nadat je in het portaal je eigen IP-adres aan de firewall van de SQL-server hebt toegevoegd:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project PortfolioApi --connection "<DB_CONNECTION>"
```

### Testrollen in Azure

Bij het starten maakt de `DbSeeder` de rollen Gast, Editor en Admin aan, plus de Admin- en
Editor-testgebruiker uit de secrets van stap 5. Een Gast maak je via **Registreren** op de site.
Een ander wachtwoord instellen:

```bash
az containerapp secret set -g "$RG" -n "$API_APP" --secrets "seed-admin-password=<nieuw>"
az containerapp revision restart -g "$RG" -n "$API_APP" \
  --revision "$(az containerapp show -g "$RG" -n "$API_APP" --query properties.latestRevisionName -o tsv)"
```

(De seeder maakt een gebruiker alleen aan als die nog niet bestaat; een bestaand wachtwoord verandert
hij niet.)

## 9. Tweede publicatie (bewijs voor gegevensbehoud)

1. Maak online als Editor een project of blogpost aan en maak een screenshot.
2. Wijzig lokaal iets kleins en zichtbaars, bijvoorbeeld de tekst in `frontend/src/components/Footer.jsx`.
3. Commit en push naar `main`; wacht tot de workflowrun groen is.
4. Ververs de site: de nieuwe footer staat online én het project uit stap 1 bestaat nog,
   omdat de gegevens in Azure SQL staan en niet in de vervangen containers.

Opnieuw inloggen is meestal niet nodig: de Data Protection-sleutels die de login-cookie beschermen staan
in de database (tabel `DataProtectionKeys`), dus ook een nieuwe API-container kan de cookie lezen.

## Problemen oplossen

| Probleem | Controle |
|---|---|
| `publish` en `deploy` worden overgeslagen | staat `AZURE_DEPLOY` op `true` en draait de run op `main`? |
| `azure/login` faalt met *AADSTS70021* | klopt de subject in stap 6 precies met `repo:<eigenaar>/<repo>:ref:refs/heads/main`? |
| Site geeft 502 | logs van de API: `az containerapp logs show -g "$RG" -n "$API_APP" --tail 50` (connectionstring, firewall) |
| Eerste verzoek na een tijd stil is traag | normaal: de apps schalen naar 0 en Azure SQL serverless pauzeert; de API probeert opnieuw (`EnableRetryOnFailure`) |
| Wijzigen geeft 400 "Ongeldig CSRF-token" | de pagina verversen; de frontend haalt bij elke schrijfactie een nieuw token op |
