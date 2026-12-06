#!/usr/bin/env bash
# Runs every test in containers: no local dotnet or node needed. Podman only.
set -euo pipefail
cd "$(dirname "$0")/.."
NET=sitedocs-test SQL=sitedocs-test-sql PW='Test_Passw0rd!'

podman network exists $NET || podman network create $NET >/dev/null
if ! podman container exists $SQL; then
  podman run -d --name $SQL --network $NET -e ACCEPT_EULA=Y -e MSSQL_PID=Express -e "MSSQL_SA_PASSWORD=$PW" \
    mcr.microsoft.com/mssql/server:2025-latest >/dev/null
fi
podman start $SQL >/dev/null
for _ in $(seq 1 30); do podman logs $SQL 2>&1 | grep -q 'Recovery is complete' && break; sleep 2; done

echo "== .NET unit + integration tests (SQL Server Express)"
podman run --rm --network $NET -e "SITEDOCS_TEST_SQL=Server=$SQL,1433;User Id=sa;Password=$PW;TrustServerCertificate=True" \
  -v "$PWD:/src:Z" -v sitedocs-nuget:/root/.nuget/packages -w /src \
  mcr.microsoft.com/dotnet/sdk:10.0 dotnet test SiteDocs.slnx

echo "== Angular tests"
podman run --rm -v "$PWD/web:/web:Z" -w /web docker.io/library/node:24-alpine \
  sh -c 'npm ci --no-audit --no-fund --loglevel=error && npx ng test --watch=false'
