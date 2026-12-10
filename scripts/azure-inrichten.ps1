<#
  Richt de Azure-omgeving voor de portfolio in (eenmalig) en zet de GitHub-instellingen voor de workflow.
  Dit is dezelfde inrichting als in docs/AZURE_STAPPEN.md, maar dan als één PowerShell-script.

  Vooraf:  az login      (met het studentenabonnement)
           gh auth login (met het GitHub-account van de repository)

  Starten (vanuit de hoofdmap van de repository):
      powershell -ExecutionPolicy Bypass -File scripts/azure-inrichten.ps1

  Het script vraagt de wachtwoorden met een verborgen prompt. Ze gaan rechtstreeks naar Azure
  (Container App-secrets) en GitHub (secret DB_CONNECTION) en worden nergens opgeslagen of getoond.
  Je kunt het script veilig opnieuw draaien: wat al bestaat, wordt overgeslagen of bijgewerkt.
#>
param(
    [string]$Location = "francecentral",
    [string]$ResourceGroup = "rg-portfolio",
    [string]$Repo = "DanielvdHeijden/Daniel.github.io",
    [string]$ApiApp = "portfolio-api",
    [string]$WebApp = "portfolio-web",
    [string]$Environment = "cae-portfolio",
    [string]$Database = "PortfolioDb",
    [string]$SqlAdmin = "portfolioadmin",
    [string]$Identity = "id-github-portfolio",
    [string]$SeedAdminEmail = "admin@example.com",
    [string]$SeedEditorEmail = "editor@example.com"
)

$ErrorActionPreference = "Stop"
# Tekst die we naar gh pipen zonder BOM versturen (Windows PowerShell 5.1 zet er anders een
# onzichtbaar teken voor, waardoor de connectionstring ongeldig wordt).
$OutputEncoding = New-Object System.Text.UTF8Encoding $false

# --- Hulpfuncties -----------------------------------------------------------------------------------

# az.cmd is een batchbestand: cmd.exe breekt argumenten met ; & of % (connectionstrings, wachtwoorden).
# Daarom roepen we de Python van de Azure CLI rechtstreeks aan.
$AzPython = @(
    "$env:ProgramFiles\Microsoft SDKs\Azure\CLI2\python.exe",
    "${env:ProgramFiles(x86)}\Microsoft SDKs\Azure\CLI2\python.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $AzPython) { throw "Azure CLI niet gevonden. Installeer met: winget install Microsoft.AzureCLI" }

function Invoke-Az {
    # Windows PowerShell 5.1 maakt van stderr-tekst van een programma anders een fatale fout;
    # we kijken zelf naar de exitcode.
    $ErrorActionPreference = "Continue"
    # Alleen de eerste woorden in de foutmelding, zodat er nooit een geheim in de uitvoer komt.
    $omschrijving = ($args | Select-Object -First 3) -join " "
    $uitvoer = & $AzPython -IBm azure.cli @args
    if ($LASTEXITCODE -ne 0) { throw "az $omschrijving is mislukt (zie de melding hierboven)." }
    return $uitvoer
}

function Test-Az {
    # $true als het az-commando slaagt (bijv. 'show' van iets dat al bestaat).
    $ErrorActionPreference = "Continue"
    & $AzPython -IBm azure.cli @args --only-show-errors *> $null
    return ($LASTEXITCODE -eq 0)
}

function Stap($tekst) { Write-Host ""; Write-Host "==> $tekst" -ForegroundColor Cyan }

function Read-Wachtwoord($vraag, $regel, $uitleg) {
    while ($true) {
        $veilig = Read-Host -Prompt $vraag -AsSecureString
        $tekst = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($veilig))
        if ($tekst -match $regel -and $tekst -notmatch '[;"''\s]') { return $tekst }
        Write-Host "  Voldoet niet: $uitleg (en geen ; `" ' of spaties)." -ForegroundColor Yellow
    }
}

# --- Controles vooraf -------------------------------------------------------------------------------

Stap "Aanmeldingen controleren"
if (-not (Test-Az account show)) { throw "Niet aangemeld bij Azure. Voer eerst 'az login' uit." }
& gh auth status *> $null
if ($LASTEXITCODE -ne 0) { throw "Niet aangemeld bij GitHub. Voer eerst 'gh auth login' uit." }

$SubscriptionId = Invoke-Az account show --query id -o tsv
$SubscriptionName = Invoke-Az account show --query name -o tsv
$TenantId = Invoke-Az account show --query tenantId -o tsv
Write-Host "  Abonnement: $SubscriptionName ($SubscriptionId)"
Write-Host "  Repository: $Repo   Regio: $Location"

# Unieke namen, afgeleid van het abonnement: bij opnieuw draaien dezelfde namen.
$suffix = ($SubscriptionId -replace '-', '').Substring(0, 8)
$Acr = "acrportfolio$suffix"
$SqlServer = "sql-portfolio-$suffix"

# --- Wachtwoorden ------------------------------------------------------------------------------------

Stap "Wachtwoorden (worden niet getoond)"
$sqlRegel = '^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{12,}$'
$seedRegel = '^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{8,}$'
$SqlPassword = Read-Wachtwoord "Wachtwoord SQL-server (beheerder $SqlAdmin)" $sqlRegel "minimaal 12 tekens met hoofdletter, kleine letter en cijfer"
$SeedAdminPassword = Read-Wachtwoord "Wachtwoord Admin-testgebruiker ($SeedAdminEmail)" $seedRegel "minimaal 8 tekens met hoofdletter, kleine letter, cijfer en speciaal teken"
$SeedEditorPassword = Read-Wachtwoord "Wachtwoord Editor-testgebruiker ($SeedEditorEmail)" $seedRegel "minimaal 8 tekens met hoofdletter, kleine letter, cijfer en speciaal teken"

$DbConnection = "Server=tcp:$SqlServer.database.windows.net,1433;Database=$Database;User ID=$SqlAdmin;Password=$SqlPassword;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"

# --- 1. Resource group en providers -----------------------------------------------------------------

Stap "Resource group $ResourceGroup"
# Bestaat de groep al (ook in een andere regio), dan gebruiken we die: de regio van een
# resource group is alleen metadata; de resources zelf krijgen -l $Location.
if (-not (Test-Az group show -n $ResourceGroup)) {
    Invoke-Az group create -n $ResourceGroup -l $Location --only-show-errors -o none
}

Stap "Resourceproviders registreren (kan een paar minuten duren)"
foreach ($p in "Microsoft.App", "Microsoft.OperationalInsights", "Microsoft.ContainerRegistry", "Microsoft.Sql", "Microsoft.ManagedIdentity") {
    Invoke-Az provider register -n $p --wait --only-show-errors -o none
}
Invoke-Az extension add --name containerapp --upgrade --yes --only-show-errors -o none

# --- 2. Container Registry --------------------------------------------------------------------------

Stap "Container Registry $Acr"
if (-not (Test-Az acr show -n $Acr -g $ResourceGroup)) {
    Invoke-Az acr create -g $ResourceGroup -n $Acr --sku Basic -l $Location --only-show-errors -o none
}
# Container Apps halen de images op met de admin-gegevens van de registry. Azure for Students
# maakt altijd een 'express'-environment; daar werkt een managed identity voor de registry niet,
# en de registry-gegevens moeten al bij het aanmaken van een app worden meegegeven.
# Het wachtwoord gaat rechtstreeks als secret naar de Container Apps en wordt niet getoond.
Invoke-Az acr update -n $Acr -g $ResourceGroup --admin-enabled true --only-show-errors -o none
$AcrUser = Invoke-Az acr credential show -n $Acr -g $ResourceGroup --query username -o tsv
$AcrPassword = Invoke-Az acr credential show -n $Acr -g $ResourceGroup --query "passwords[0].value" -o tsv

# --- 3. Azure SQL -----------------------------------------------------------------------------------

Stap "SQL-server $SqlServer"
if (Test-Az sql server show -g $ResourceGroup -n $SqlServer) {
    Invoke-Az sql server update -g $ResourceGroup -n $SqlServer --admin-password $SqlPassword --only-show-errors -o none
} else {
    Invoke-Az sql server create -g $ResourceGroup -n $SqlServer -l $Location `
        --admin-user $SqlAdmin --admin-password $SqlPassword --only-show-errors -o none
}
Invoke-Az sql server firewall-rule create -g $ResourceGroup -s $SqlServer -n AllowAzureServices `
    --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0 --only-show-errors -o none

Stap "Database $Database (serverless, free offer met AutoPause)"
if (-not (Test-Az sql db show -g $ResourceGroup -s $SqlServer -n $Database)) {
    Invoke-Az sql db create -g $ResourceGroup -s $SqlServer -n $Database `
        --edition GeneralPurpose --compute-model Serverless --family Gen5 --capacity 2 `
        --use-free-limit true --free-limit-exhaustion-behavior AutoPause `
        --backup-storage-redundancy Local --only-show-errors -o none
}

# --- 4. Container Apps ------------------------------------------------------------------------------

Stap "Container Apps-environment $Environment"
if (-not (Test-Az containerapp env show -g $ResourceGroup -n $Environment)) {
    Invoke-Az containerapp env create -g $ResourceGroup -n $Environment -l $Location --only-show-errors -o none
}

$apiSecrets = @(
    "db-connection=$DbConnection",
    "seed-admin-password=$SeedAdminPassword",
    "seed-editor-password=$SeedEditorPassword"
)
$apiEnv = @(
    "ConnectionStrings__PortfolioDb=secretref:db-connection",
    "ReverseProxy__TlsTerminatedByIngress=true",
    "Seed__Admin__Email=$SeedAdminEmail",
    "Seed__Admin__Password=secretref:seed-admin-password",
    "Seed__Editor__Email=$SeedEditorEmail",
    "Seed__Editor__Password=secretref:seed-editor-password"
)

# De API krijgt een eigen publiek HTTPS-adres: express-environments hebben geen intern netwerk
# tussen apps. De API controleert zelf login, rollen en CSRF-token.
Stap "API-app $ApiApp (HTTPS-ingress)"
if (Test-Az containerapp show -g $ResourceGroup -n $ApiApp) {
    Invoke-Az containerapp secret set -g $ResourceGroup -n $ApiApp --secrets @apiSecrets --only-show-errors -o none
    Invoke-Az containerapp update -g $ResourceGroup -n $ApiApp --set-env-vars @apiEnv --only-show-errors -o none
} else {
    Invoke-Az containerapp create -g $ResourceGroup -n $ApiApp --environment $Environment `
        --image mcr.microsoft.com/k8se/quickstart:latest `
        --ingress external --target-port 8080 `
        --registry-server "$Acr.azurecr.io" --registry-username $AcrUser --registry-password $AcrPassword `
        --min-replicas 0 --max-replicas 1 `
        --secrets @apiSecrets --env-vars @apiEnv --only-show-errors -o none
}
$ApiFqdn = Invoke-Az containerapp show -g $ResourceGroup -n $ApiApp --query properties.configuration.ingress.fqdn -o tsv

Stap "Web-app $WebApp (publieke HTTPS-ingress)"
if (-not (Test-Az containerapp show -g $ResourceGroup -n $WebApp)) {
    Invoke-Az containerapp create -g $ResourceGroup -n $WebApp --environment $Environment `
        --image mcr.microsoft.com/k8se/quickstart:latest `
        --ingress external --target-port 8080 `
        --registry-server "$Acr.azurecr.io" --registry-username $AcrUser --registry-password $AcrPassword `
        --min-replicas 0 --max-replicas 1 `
        --env-vars "API_URL=https://$ApiFqdn" --only-show-errors -o none
}
$WebFqdn = Invoke-Az containerapp show -g $ResourceGroup -n $WebApp --query properties.configuration.ingress.fqdn -o tsv

# --- 5. Toegang voor GitHub Actions (OIDC, zonder wachtwoord) ---------------------------------------

Stap "Managed identity $Identity voor GitHub Actions"
if (-not (Test-Az identity show -g $ResourceGroup -n $Identity)) {
    Invoke-Az identity create -g $ResourceGroup -n $Identity -l $Location --only-show-errors -o none
}
$ClientId = Invoke-Az identity show -g $ResourceGroup -n $Identity --query clientId -o tsv
$PrincipalId = Invoke-Az identity show -g $ResourceGroup -n $Identity --query principalId -o tsv

if (-not (Test-Az identity federated-credential show -g $ResourceGroup --identity-name $Identity -n github-main)) {
    Invoke-Az identity federated-credential create -g $ResourceGroup --identity-name $Identity -n github-main `
        --issuer https://token.actions.githubusercontent.com `
        --subject "repo:${Repo}:ref:refs/heads/main" `
        --audiences api://AzureADTokenExchange --only-show-errors -o none
}
# GitHub gebruikt in het OIDC-token ook een vorm met vaste ID's:
# repo:<eigenaar>@<eigenaar-id>/<repo>@<repo-id>:ref:refs/heads/main. Die vertrouwen we ook.
$repoInfo = & gh api "repos/$Repo" --jq '"\(.owner.login)@\(.owner.id)/\(.name)@\(.id)"'
if ($LASTEXITCODE -ne 0) { throw "gh api repos/$Repo is mislukt." }
if (-not (Test-Az identity federated-credential show -g $ResourceGroup --identity-name $Identity -n github-main-ids)) {
    Invoke-Az identity federated-credential create -g $ResourceGroup --identity-name $Identity -n github-main-ids `
        --issuer https://token.actions.githubusercontent.com `
        --subject "repo:${repoInfo}:ref:refs/heads/main" `
        --audiences api://AzureADTokenExchange --only-show-errors -o none
}

$rgId = Invoke-Az group show -n $ResourceGroup --query id -o tsv
$acrId = Invoke-Az acr show -n $Acr -g $ResourceGroup --query id -o tsv
foreach ($rol in @(@("Contributor", $rgId), @("AcrPush", $acrId))) {
    # Een nieuwe identity is soms nog niet overal bekend: een paar keer opnieuw proberen.
    for ($poging = 1; $poging -le 6; $poging++) {
        if (Test-Az role assignment create --assignee-object-id $PrincipalId --assignee-principal-type ServicePrincipal `
                --role $rol[0] --scope $rol[1]) { break }
        if ($poging -eq 6) { throw "Rol $($rol[0]) toekennen is mislukt." }
        Start-Sleep -Seconds 15
    }
}

# --- 6. GitHub-variabelen en secret -----------------------------------------------------------------

Stap "GitHub-instellingen voor $Repo"
$variabelen = [ordered]@{
    AZURE_CLIENT_ID       = $ClientId
    AZURE_TENANT_ID       = $TenantId
    AZURE_SUBSCRIPTION_ID = $SubscriptionId
    AZURE_RESOURCE_GROUP  = $ResourceGroup
    ACR_NAME              = $Acr
    SQL_SERVER            = $SqlServer
    API_APP               = $ApiApp
    WEB_APP               = $WebApp
    AZURE_DEPLOY          = "true"
}
foreach ($naam in $variabelen.Keys) {
    & gh variable set $naam --repo $Repo --body $variabelen[$naam]
    if ($LASTEXITCODE -ne 0) { throw "gh variable set $naam is mislukt." }
}
# Via stdin, zodat de connectionstring niet als argument zichtbaar is.
$DbConnection | & gh secret set DB_CONNECTION --repo $Repo
if ($LASTEXITCODE -ne 0) { throw "gh secret set DB_CONNECTION is mislukt." }

Stap "Klaar"
Write-Host "  Registry:     $Acr.azurecr.io"
Write-Host "  SQL-server:   $SqlServer.database.windows.net"
Write-Host "  Website:      https://$WebFqdn  (werkt na de eerste workflowrun)"
Write-Host "  Volgende stap: push naar main of start 'Portfolio CI en CD' in het tabblad Actions."
