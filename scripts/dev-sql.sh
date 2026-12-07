#!/usr/bin/env bash
# Starts SQL Server Express for local dev on localhost:1433 (matches appsettings.json).
set -euo pipefail
NAME=sitedocs-dev-sql
if podman container exists "$NAME"; then
  podman start "$NAME" >/dev/null
else
  podman run -d --name "$NAME" -p 127.0.0.1:1433:1433 \
    -e ACCEPT_EULA=Y -e MSSQL_PID=Express -e 'MSSQL_SA_PASSWORD=Dev_Passw0rd!' \
    -v sitedocs-dev-sql:/var/opt/mssql \
    mcr.microsoft.com/mssql/server:2022-latest >/dev/null
fi
for _ in $(seq 1 30); do
  podman logs "$NAME" 2>&1 | grep -q 'Recovery is complete' && { echo "SQL Server ready on localhost:1433"; exit 0; }
  sleep 2
done
echo "SQL Server did not become ready" >&2; exit 1
