# Deploy to demo4.starandstream.com

| Piece | Value |
| --- | --- |
| Checkout | `/data/code/demo4.starandstream.com` |
| App container | `demo4-sitedocs` on `127.0.0.1:3015` (3010–3014 are taken) |
| SQL Server | `demo4-sql`, 2022 Express, volume `demo4-sqldata`, network `demo4-net`. sa password generated on first deploy into `~/.config/demo4/sql.env` |
| Uploaded files | `/data/demo4/uploads` on the host (bind mount) |
| nginx config | `/data/nginx/conf.d/demo4.starandstream.com.conf` |
| Secrets | GitHub repo secrets, else `/data/env/demo4.env` (rendered from `/data/secrets`) |

## One-time setup

1. **DNS:** A record `demo4.starandstream.com` → VPS IP.
2. **Secrets.** GitHub repo secrets win. Any one not set there is read from the `demo4` env in the VPS secrets store (`/data/env/demo4.env`).

   | Name | Needed | Use |
   | --- | --- | --- |
   | `VPS_IP`, `VPS_USERNAME`, `VPS_SSH_KEY` | yes (GitHub only) | SSH to the VPS |
   | `DEMO_USERNAME`, `DEMO_PASSWORD` | yes | App sign-in → `Auth__Username` / `Auth__Password` |
   | `BASIC_AUTH_USER`, `BASIC_AUTH_PASSWORD` | optional | nginx gate. User is `demo4-admin`. Unset both = no gate (the deploy strips the `# AUTH` lines) |

   Local copy of the same values: `.env` (git-ignored).
   Sync them to GitHub: `for k in DEMO_USERNAME DEMO_PASSWORD BASIC_AUTH_USER BASIC_AUTH_PASSWORD; do grep -m1 "^$k=" .env | cut -d= -f2- | tr -d '\n' | gh secret set "$k"; done`

   SQL Server's password is not a secret you set. The first deploy generates it and keeps it in `~/.config/demo4/sql.env` on the VPS. Do not delete that file while the `demo4-sqldata` volume exists.

   Why 2022 and not 2025: the 2025 image crashed at startup on this VPS (fatal error in `sqlpal.dll`). The old `demo4-mssql` volume is unused: `podman volume rm demo4-mssql`.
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
podman logs demo4-sql | tail
curl -s http://127.0.0.1:3015/healthz
ls -R /data/demo4/uploads | head
PW=$(cut -d= -f2- ~/.config/demo4/sql.env); podman exec demo4-sql /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$PW" -d SiteDocs \
  -Q "SELECT TOP 10 Title, Status, StoragePath FROM Documents ORDER BY UploadedAtUtc DESC"
```

**Rollback:** images are tagged by commit (the 3 newest are kept).
```bash
podman images localhost/demo4-sitedocs
podman rm -f demo4-sitedocs   # then re-run the `podman run` line from deploy.yml with the older tag
```

**Backup:** the `demo4-sqldata` volume plus `/data/demo4/uploads`. Back them up together: rows and files must match.
