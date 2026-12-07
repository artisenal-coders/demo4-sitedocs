# SiteDocs: construction document register (demo)

One-page demo app: upload documents into discipline folders, review them through a simple workflow, and see register totals at a glance.
Live target: **https://demo4.starandstream.com**

**Stack:** ASP.NET Core 10 · EF Core 10 · SQL Server 2025 Express · Angular 21 (standalone, signals, zoneless) · Vitest · xUnit · Testcontainers · Podman · nginx · GitHub Actions

## Architecture

```
src/
  SiteDocs.Domain/          Document aggregate + workflow rules. No dependencies.
  SiteDocs.Application/     Use cases (DocumentService), ports (IDocumentRepository, IFileStore, IUploadPolicy),
                            DTOs, Result/AppError. Knows nothing about HTTP, EF or disk.
  SiteDocs.Infrastructure/  EF Core + SQL Server (DbContext, mapping, migrations, repository),
                            LocalFileStore (disk), startup migrator.
  SiteDocs.Api/             Controllers (HTTP adapter only), composition root, ProblemDetails mapping.
tests/
  SiteDocs.UnitTests/       Domain, policy, service (hand-written fakes), file store.
  SiteDocs.IntegrationTests/ Real HTTP → real SQL Server → real disk (WebApplicationFactory).
web/src/app/
  core/                     models, DocumentsApi (HTTP only), pure helpers
  documents/                DocumentsStore (signals ViewModel) + feature components
  ui/                       presentational pieces (icon, status pill, thumbnail)
```

Dependencies point inward: `Api → Infrastructure → Application → Domain`.

| Principle | Where |
| --- | --- |
| **S**ingle responsibility | Controller = HTTP. Service = use cases. Repository = queries. FileStore = disk. Policy = upload rules. |
| **O**pen/closed | New file type = one line in `UploadPolicy.AllowedTypes`. New storage = new `IFileStore`, no service change. |
| **L**iskov | `InMemoryFileStore` / `LocalFileStore` are swappable; tests prove the contract. |
| **I**nterface segregation | Small ports: repository, file store, upload policy. No god interface. |
| **D**ependency inversion | Application owns the interfaces; Infrastructure implements them. |
| **DRY** | Limits live once (`Document.TitleMaxLength` → validation, EF columns, DTO). Workflow lives once (domain → `allowedNextStatuses` in the DTO → UI). Upload rules live once (server → `/upload-rules` → browser pre-check). Error → HTTP mapping lives once (`ResultHttpExtensions`). |

### Files and the database

- File bytes go to disk: `{Storage:RootPath}/yyyy/MM/{guid}{ext}`. On the VPS that is `/data/demo4/uploads`.
- The **relative** path is stored in `Documents.StoragePath` (unique index), plus the original name, content type, size and SHA-256.
- Relative paths mean the root can move (new disk, blob storage) with no data migration.
- Paths are server-generated. The client's file name is never used on disk, and resolve rejects path traversal.

### Sign-in

Two layers on the live site:

1. **nginx basic auth** (`BASIC_AUTH_USER` = `demo4-admin`): keeps bots and crawlers off the demo.
2. **App sign-in** (`DEMO_USERNAME` / `DEMO_PASSWORD` → `Auth__Username` / `Auth__Password`): ASP.NET Core cookie auth.

- `CredentialValidator` (Application) hashes both sides with SHA-256, then `FixedTimeEquals`: no timing leak.
- Cookie `sitedocs.auth`: HttpOnly, SameSite=Strict, Secure over https, 8 h sliding.
- `[Authorize]` on `DocumentsController`. API returns 401, never a redirect. The SPA shows the form on any 401.
- Login is rate-limited: 10 tries per IP per minute → 429.
- No login configured = the app does not start (`ValidateOnStart`).

### Upload safety

Extension allowlist + magic-byte check · size bound in app, Kestrel and nginx · streamed to disk in 80 KB chunks · atomic rename · file deleted if the DB write fails · `nosniff` + `Content-Disposition` on download.

## Run locally (Podman only)

```bash
./scripts/test.sh            # all tests in containers: .NET (with SQL Server Express) + Angular
```

With the SDKs installed (`sudo pacman -S dotnet-sdk aspnet-runtime nodejs npm`):

```bash
./scripts/dev-sql.sh                                        # SQL Server Express on localhost:1433
# the app refuses to start without a login; take it from .env (git-ignored)
Auth__Username=$(grep -m1 '^DEMO_USERNAME=' .env | cut -d= -f2-) \
Auth__Password=$(grep -m1 '^DEMO_PASSWORD=' .env | cut -d= -f2-) \
dotnet watch --project src/SiteDocs.Api run --urls http://localhost:5000
cd web && npm ci && npx ng serve                            # http://localhost:4200
```

Build the production image: `podman build -t sitedocs -f Containerfile .`

New migration: `dotnet ef migrations add <Name> -p src/SiteDocs.Infrastructure -s src/SiteDocs.Api -o Persistence/Migrations`

## API

All `/api/documents` routes need the sign-in cookie (401 without it).

| Method | Path | Notes |
| --- | --- | --- |
| POST | `/api/auth/login` | `{ "username", "password" }` → 200 + cookie, 401, or 429 |
| POST | `/api/auth/logout` | 204, clears the cookie |
| GET | `/api/auth/session` | 200 `{ "username" }` or 401 |
| GET | `/api/documents?category=&status=&search=&page=&pageSize=` | paged, pageSize ≤ 100 |
| GET | `/api/documents/summary` | counts per status and folder, total bytes |
| GET | `/api/documents/upload-rules` | max size + allowed extensions |
| POST | `/api/documents` | multipart: `file`, `category`, optional `title` → 201 |
| GET | `/api/documents/{id}/file` | download, range requests |
| PATCH | `/api/documents/{id}/status` | `{ "status": "InReview" }` → 200, or 409 when the workflow forbids it |
| DELETE | `/api/documents/{id}` | 204 |
| GET | `/healthz` | includes a database check |

## Deploy

Push to `main` → GitHub Actions runs all tests → SSH to the VPS → build the image with Podman → run → health check → nginx. See [`docs/DEPLOY.md`](docs/DEPLOY.md).

## Known gaps (say these before they ask)

- One shared demo login from config, no user table. Real: OIDC (Entra ID / Auth0) + per-project authorization.
- Data protection keys live in the container, so a redeploy signs everyone out. Real: persist keys (volume, Redis, or Key Vault).
- App connects as `sa`. Real: a least-privilege login per app.
- No malware scan, no thumbnails, no revisions/versioning, no audit trail.
- Single node. Local disk ties files to one VPS; blob storage behind `IFileStore` fixes that.
