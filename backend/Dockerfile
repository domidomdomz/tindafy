# Multi-stage Linux image for Koyeb / Cloud Run / Render.
# Build from repo root:
#   docker build -f backend/Dockerfile -t tindafy-api .

FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY global.json ./
COPY backend/Directory.Build.props backend/
COPY backend/src/Tindafy.Api/Tindafy.Api.csproj backend/src/Tindafy.Api/
RUN dotnet restore backend/src/Tindafy.Api/Tindafy.Api.csproj

COPY backend/src/Tindafy.Api/ backend/src/Tindafy.Api/
RUN dotnet publish backend/src/Tindafy.Api/Tindafy.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Database__MigrateOnStartup=true \
    Demo__SeedOnStartup=true

EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "Tindafy.Api.dll"]
