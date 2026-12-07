# Deploy to demo4.starandstream.com

| Piece | Value |
| --- | --- |
| Checkout | `/data/code/demo4.starandstream.com` |
| App container | `demo4-sitedocs` on `127.0.0.1:3015` (3010–3014 are taken) |
| SQL Server | `demo4-mssql`, Express edition, volume `demo4-mssql`, network `demo4-net` |
| Uploaded files | `/data/demo4/uploads` on the host (bind mount) |
| nginx config | `/data/nginx/conf.d/demo4.starandstream.com.conf` |
| Secrets | GitHub repo secrets, else `/data/env/demo4.env` (rendered from `/data/secrets`) |

## One-time setup

1. **DNS:** A record `demo4.starandstream.com` → VPS IP.
2. **Secrets.** GitHub repo secrets win. Any one not set there is read from the `demo4` env in the VPS secrets store (`/data/env/demo4.env`).

   | Name | Needed | Use |
   | --- | --- | --- |
   | `VPS_IP`, `VPS_USERNAME`, `VPS_SSH_KEY` | yes (GitHub only) | SSH to the VPS |
   | `MSSQL_SA_PASSWORD` | yes | SQL Server. 8+ chars, 3 of upper/lower/digit/symbol. No `;` `'` `"` |
   | `DEMO_USERNAME`, `DEMO_PASSWORD` | yes | App sign-in → `Auth__Username` / `Auth__Password` |
   | `BASIC_AUTH_USER`, `BASIC_AUTH_PASSWORD` | optional | nginx gate. User is `demo4-admin`. Unset both = no gate (the deploy strips the `# AUTH` lines) |

   Local copy of the same values: `.env` (git-ignored).
   Sync them to GitHub: `for k in MSSQL_SA_PASSWORD DEMO_USERNAME DEMO_PASSWORD BASIC_AUTH_USER BASIC_AUTH_PASSWORD; do grep -m1 "^$k=" .env | cut -d= -f2- | tr -d '\n' | gh secret set "$k"; done`

   **Note:** `MSSQL_SA_PASSWORD` is fixed when the `demo4-mssql` volume is first created. Changing the secret later breaks the app's connection. Change it inside SQL Server too, or drop the volume (data loss).
3. **RAM:** SQL Server needs about 2 GB. Check with `free -h`. The container is capped at 1.5 GB of buffer memory.
4. **Repo access from the VPS:** the VPS clones over SSH. Make sure its key can read the new repo (account key, or add a deploy key).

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
