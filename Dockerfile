# syntax=docker/dockerfile:1

# ---------- 1. Web build (React + Vite) ----------
FROM node:22.23.5-alpine AS web-build
WORKDIR /web
COPY web/package.json web/package-lock.json web/.npmrc ./
RUN npm ci --no-audit --no-fund
COPY web/ ./
RUN npm run build

# ---------- 2. API build (.NET) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0.301 AS api-build
WORKDIR /src
# Restore first (cached unless project files or build settings change).
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/OntologyPlayground.Domain/OntologyPlayground.Domain.csproj src/OntologyPlayground.Domain/
COPY src/OntologyPlayground.Application/OntologyPlayground.Application.csproj src/OntologyPlayground.Application/
COPY src/OntologyPlayground.Infrastructure/OntologyPlayground.Infrastructure.csproj src/OntologyPlayground.Infrastructure/
COPY src/OntologyPlayground.Infrastructure.Semantics/OntologyPlayground.Infrastructure.Semantics.csproj src/OntologyPlayground.Infrastructure.Semantics/
COPY src/OntologyPlayground.ServiceDefaults/OntologyPlayground.ServiceDefaults.csproj src/OntologyPlayground.ServiceDefaults/
COPY src/OntologyPlayground.Api/OntologyPlayground.Api.csproj src/OntologyPlayground.Api/
RUN dotnet restore src/OntologyPlayground.Api/OntologyPlayground.Api.csproj
COPY src/ src/
RUN dotnet publish src/OntologyPlayground.Api/OntologyPlayground.Api.csproj \
    --configuration Release --no-restore --output /app/publish -p:UseAppHost=false

# ---------- 3. Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0.15 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_NOLOGO=true
COPY --from=api-build /app/publish ./
COPY --from=web-build /web/dist ./wwwroot
# Bundled sample databases with their licenses (read from /app/samples; sessions go to /tmp).
COPY samples/ ./samples/
EXPOSE 8080
# Non-root user shipped with the .NET images (full hardening is planned for M6).
USER $APP_UID
ENTRYPOINT ["dotnet", "OntologyPlayground.Api.dll"]
