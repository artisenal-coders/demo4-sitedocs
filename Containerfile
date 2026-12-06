# ---- 1. Angular build ----
FROM docker.io/library/node:24-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY web/ ./
RUN npx ng build --configuration production

# ---- 2. .NET publish (restore layer cached on csproj changes only) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY Directory.Build.props .editorconfig ./
COPY src/SiteDocs.Domain/SiteDocs.Domain.csproj src/SiteDocs.Domain/
COPY src/SiteDocs.Application/SiteDocs.Application.csproj src/SiteDocs.Application/
COPY src/SiteDocs.Infrastructure/SiteDocs.Infrastructure.csproj src/SiteDocs.Infrastructure/
COPY src/SiteDocs.Api/SiteDocs.Api.csproj src/SiteDocs.Api/
RUN dotnet restore src/SiteDocs.Api/SiteDocs.Api.csproj
COPY src/ src/
RUN dotnet publish src/SiteDocs.Api/SiteDocs.Api.csproj -c Release -o /app --no-restore

# ---- 3. Runtime: small, non-root ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist/web/browser ./wwwroot
RUN mkdir -p /app/data/uploads && chown -R $APP_UID /app/data
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080 \
    Storage__RootPath=/app/data/uploads
EXPOSE 8080
ENTRYPOINT ["dotnet", "SiteDocs.Api.dll"]
