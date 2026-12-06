# Deploy to demo4.starandstream.com

Same pattern as `demo3-voice`: GitHub Actions SSHes to the VPS, the VPS pulls the repo, builds with Podman, and host nginx proxies to a loopback port.

| Piece | Value |
| --- | --- |
| Checkout | `/data/code/demo4.starandstream.com` |
| App container | `demo4-sitedocs` on `127.0.0.1:3015` (3010–3014 are taken) |
| SQL Server | `demo4-mssql`, Express edition, volume `demo4-mssql`, network `demo4-net` |
| Uploaded files | `/data/demo4/uploads` on the host (bind mount) |
| nginx config | `/data/nginx/conf.d/demo4.starandstream.com.conf` |
| Secrets | `/data/env/demo4.env`, rendered from `/data/secrets` |

## One-time setup

1. **DNS:** A record `demo4.starandstream.com` → VPS IP.
2. **RAM:** SQL Server needs about 2 GB. Check with `free -h`. The container is capped at 1.5 GB of buffer memory.
3. **Secrets store:** add to the `demo4` env (rendered to `/data/env/demo4.env`):
   ```
   MSSQL_SA_PASSWORD=<12+ chars, upper, lower, digit, symbol; no ; ' or ">
   BASIC_AUTH_USER=<optional>
   BASIC_AUTH_PASSWORD=<optional>
   ```
   `BASIC_AUTH_USER` / `BASIC_AUTH_PASSWORD` can instead be **GitHub repo secrets** (they win if both exist).
   Leave them unset everywhere to make the demo public. The deploy then strips the auth lines from the nginx config.
4. **GitHub repo secrets:** `VPS_IP`, `VPS_USERNAME`, `VPS_SSH_KEY` (same as your other repos), plus optional `BASIC_AUTH_USER`, `BASIC_AUTH_PASSWORD`.
5. **Repo access from the VPS:** the VPS clones over SSH. Make sure its key can read the new repo (account key, or add a deploy key).

## Ship

```bash
git push origin main
gh run watch
```

The first deploy also gets the TLS certificate (HTTP block first, then certbot, then the full config).

## Operate

```bash
podman logs -f demo4-sitedocs
podman logs demo4-mssql | tail
curl -s http://127.0.0.1:3015/healthz
ls -R /data/demo4/uploads | head
podman exec demo4-mssql /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$PW" -d SiteDocs \
  -Q "SELECT TOP 10 Title, Status, StoragePath FROM Documents ORDER BY UploadedAtUtc DESC"
```

**Rollback:** images are tagged by commit (the 3 newest are kept).
```bash
podman images localhost/demo4-sitedocs
podman rm -f demo4-sitedocs   # then re-run the `podman run` line from deploy.yml with the older tag
```

**Backup:** the `demo4-mssql` volume plus `/data/demo4/uploads`. Back them up together: rows and files must match.
