# Build from repository root: docker build -t shopera-api:local .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore Shopera.Api/Shopera.Api.csproj
RUN dotnet publish Shopera.Api/Shopera.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0

COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "Shopera.Api.dll"]
