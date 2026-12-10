# Dockerfile voor de API. Bouwcontext: de map api/ (docker build api).
# Drie eindresultaten uit één bestand:
#   - (standaard) de API-image: alleen de ASP.NET Core-runtime + de gepubliceerde DLL's
#   - --target migrate: een kleine image met de EF Core-migratiebundle (lokaal gebruikt door Compose)

# 1. Bouwen met de SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Eerst alleen het projectbestand: zo blijft de restore-laag in de cache als alleen code wijzigt.
COPY PortfolioApi/PortfolioApi.csproj PortfolioApi/
RUN dotnet restore PortfolioApi/PortfolioApi.csproj
COPY PortfolioApi/ PortfolioApi/
RUN dotnet publish PortfolioApi/PortfolioApi.csproj -c Release -o /out --no-restore /p:UseAppHost=false

# 2. Migratiebundle maken (uitvoerbaar bestand dat de EF Core-migraties toepast)
FROM build AS bundle
COPY dotnet-tools.json ./
RUN dotnet tool restore
RUN dotnet tool run dotnet-ef migrations bundle \
        --project PortfolioApi/PortfolioApi.csproj \
        --configuration Release \
        --output /bundle/efbundle

# 3a. Image die alleen de migraties toepast. De connectionstring komt uit de omgevingsvariabele
#     ConnectionStrings__PortfolioDb (of uit --connection).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrate
WORKDIR /migrate
COPY --from=bundle /bundle/efbundle .
USER $APP_UID
ENTRYPOINT ["./efbundle"]

# 3b. De API zelf: alleen de runtime, geen SDK of broncode. Draait als niet-root-gebruiker op poort 8080.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PortfolioApi.dll"]
