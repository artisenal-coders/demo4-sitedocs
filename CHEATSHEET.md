# C# + Angular interview cheatsheet (SIMPEL)

## 0. Know the company (60 seconds)

- **SIMPEL** (Project Simpel Pty Ltd). Sydney HQ. Offices: Canberra, Perth, London. Founded 2018. CTO and co-founder: Peter Ciceran.
- **Product:** unified construction management platform, software and their own site-access hardware (turnstiles, biometrics, kiosks).
- **Modules:** Project Essentials (document mgmt, drawings, BIM viewer, RFIs, workflows), Safety (inductions, SWMS, permits, incidents), Quality (QA forms, defects, ITPs), Site Access, Bookings & Warehousing, Reporting & Analytics (dashboards, **OData API**), Bolt AI.
- **Customers:** developers, contractors, defence and high security. Lendlease, Multiplex, BESIX Watpac and others.
- **Scale claims:** 375k+ users, 15k+ orgs, $100bn+ of projects.
- **Security:** IRAP assessed to PROTECTED. Data sovereignty by region. SOC/MDR monitoring.
- **Values:** client focus, simplify the complex, resilience, excellence. About page: "one data set", "no duplication".

**Hooks to use in answers:**
1. Multi-tenant data isolation (orgs → projects → users). Row filter on every query (EF global query filter on `TenantId`).
2. Big file uploads: drawings, BIM models. Streaming, chunked/resumable, blob storage, presigned URLs.
3. Audit trail and immutability: compliance + IRAP. Who changed what, when.
4. Offline and flaky networks on construction sites: retries, idempotency keys, sync queues.
5. OData: `$filter`, `$select`, `$expand`, `$top/$skip`. ASP.NET Core has `Microsoft.AspNetCore.OData`.
6. Hardware events (turnstiles) → high write volume, queues, idempotent handlers.

Questions to ask them:
- Monolith or services? .NET version? Angular version? Still on NgModules or standalone + signals?
- How do you do multi-tenancy and data residency (AU vs UK)?
- Cloud (Azure? AWS?) and how does IRAP shape the dev workflow?
- How do the team ship: PR review, CI, release cadence, feature flags?

---

## 1. CachyOS + Code-OSS setup

```bash
sudo pacman -S --needed dotnet-sdk aspnet-runtime nodejs npm
dotnet --info && node -v
dotnet tool install --global dotnet-ef        # EF migrations CLI. Add ~/.dotnet/tools to PATH
```

Code-OSS uses Open VSX, not the Microsoft marketplace. **C# Dev Kit is not available.**
- C#: `muhammad-sammy.csharp` (OmniSharp/Roslyn + netcoredbg debugger)
- Angular: `Angular.ng-template`
- Fish PATH: `fish_add_path ~/.dotnet/tools`

If they give you a VM with Visual Studio or Rider: F12 go to def, Shift+F12 refs, Ctrl+. quick fix, F5 debug, F9 breakpoint.

---

## 2. dotnet CLI

```bash
dotnet new webapi -n Foo --use-controllers   # controllers template
dotnet new webapi -n Foo                     # minimal API template
dotnet new xunit -n Foo.Tests
dotnet new sln && dotnet sln add **/*.csproj
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add reference ../Foo/Foo.csproj
dotnet build | run | test | watch run | publish -c Release
dotnet ef migrations add Init
dotnet ef database update
dotnet test --filter "FullyQualifiedName~Upload"
```

---

## 3. C# quick reference

```csharp
// Types
int, long, decimal (money!), double, bool, string, char, DateTime, DateTimeOffset, Guid, DateOnly
string? maybe = null;                // nullable reference type (with <Nullable>enable)
int? n = null; n ?? 0; n?.ToString(); x ??= "default";

// Records: immutable value-equality DTOs
public record DocumentDto(Guid Id, string Title);
var b = a with { Title = "New" };    // copy with change

// Class with required + init
public class Doc { public required string Title { get; init; } }

// Primary constructor (C# 12): DI without boilerplate
public class Svc(AppDbContext db, ILogger<Svc> log) { }

// Pattern matching
var msg = status switch {
    Status.Draft => "draft",
    Status.Approved or Status.Rejected => "final",
    _ => "other"
};
if (obj is Document { Status: Status.Draft } d) { }
if (list is [var first, .., var last]) { }

// Collections
List<T>, Dictionary<K,V>, HashSet<T>, Queue<T>, IEnumerable<T> (lazy), IReadOnlyList<T>
int[] xs = [1, 2, 3];                // collection expression (C# 12)
dict.TryGetValue(k, out var v); dict.GetValueOrDefault(k);

// Interfaces + generics
public interface IRepo<T> where T : class { Task<T?> GetAsync(Guid id, CancellationToken ct); }

// Extension method
public static class StrExt { public static bool IsBlank(this string? s) => string.IsNullOrWhiteSpace(s); }

// Exceptions
try { } catch (IOException ex) when (ex.HResult == 32) { } finally { }
throw new ArgumentException("bad", nameof(arg));
ArgumentNullException.ThrowIfNull(x);

// Resource cleanup
using var stream = File.OpenRead(path);        // disposes at end of scope
await using var conn = new SqlConnection(cs);  // IAsyncDisposable

// Strings
$"Hi {name}, {total:C} {date:yyyy-MM-dd}"; """raw "quotes" ok"""; "abc"u8 (UTF-8 bytes)
```

**Value vs reference:** `struct`/`record struct` copied by value. `class`/`record` by reference.
**`IEnumerable` vs `IQueryable`:** IEnumerable runs in memory. IQueryable builds an expression tree → SQL. Filter on IQueryable before `ToList()`.
**`Span<T>`:** stack/slice view, no allocation. Great for parsing bytes.

---

## 4. LINQ

```csharp
items.Where(x => x.Active)
     .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Name)
     .Select(x => new { x.Id, x.Name })
     .Skip((page - 1) * size).Take(size)
     .ToList();

items.GroupBy(x => x.Category).Select(g => new { g.Key, Count = g.Count(), Total = g.Sum(x => x.Size) });
items.Any(x => x.Bad); items.All(...); items.Count(...);
items.First() / FirstOrDefault() / Single() / SingleOrDefault();  // Single throws if > 1
items.ToDictionary(x => x.Id); items.ToLookup(x => x.Cat);
items.SelectMany(x => x.Children);
items.DistinctBy(x => x.Email); items.MaxBy(x => x.Score); items.Chunk(100);
a.Join(b, x => x.Id, y => y.AId, (x, y) => new { x, y });
```

Deferred execution: nothing runs until you enumerate (`foreach`, `ToList`, `Count`). Enumerating twice = query twice.

---

## 5. async / await

```csharp
public async Task<Doc?> GetAsync(Guid id, CancellationToken ct)
    => await db.Docs.FirstOrDefaultAsync(d => d.Id == id, ct);

var (a, b) = (TaskA(), TaskB()); await Task.WhenAll(a, b);   // run in parallel
```

Rules:
1. Async all the way. Never `.Result` / `.Wait()` → deadlocks, thread starvation.
2. Pass `CancellationToken` down. ASP.NET gives one per request (client disconnect).
3. `async void` only for event handlers.
4. One `DbContext` = one query at a time. Do not `Task.WhenAll` on the same context.
5. `ValueTask` only when hot path often completes synchronously. Measure first.
6. `ConfigureAwait(false)` matters in libraries, not ASP.NET Core apps (no sync context).

---

## 6. ASP.NET Core

### Program.cs shape
```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cs));
builder.Services.AddScoped<IDocService, DocService>();
var app = builder.Build();
app.UseExceptionHandler(); app.UseHttpsRedirection();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization();
app.MapControllers();
app.Run();
```

### Middleware order matters
ExceptionHandler → HSTS/HTTPS → StaticFiles → Routing → CORS → **Authentication → Authorization** → endpoints.
Custom: `app.Use(async (ctx, next) => { /* before */ await next(); /* after */ });`

### DI lifetimes
| Lifetime | One per | Use for |
| --- | --- | --- |
| Singleton | app | stateless, thread-safe, caches, HttpClient factory |
| Scoped | HTTP request | DbContext, unit of work, anything using DbContext |
| Transient | resolve | light stateless helpers |

**Captive dependency bug:** singleton holds a scoped service → stale DbContext across requests. Fix: inject `IServiceScopeFactory`.
HttpClient: use `builder.Services.AddHttpClient<MyClient>()`. Never `new HttpClient()` per call (socket exhaustion).

### Controller
```csharp
[ApiController]                         // auto 400 on invalid model, infers [FromBody]
[Route("api/documents")]
public class DocumentsController(IDocService svc) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DocDto>> Get(Guid id, CancellationToken ct)
        => await svc.GetAsync(id, ct) is { } d ? Ok(d) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Create(CreateDocRequest req, CancellationToken ct)
    {
        var d = await svc.CreateAsync(req, ct);
        return CreatedAtAction(nameof(Get), new { id = d.Id }, d);   // 201 + Location
    }
}
```

Binding sources: `[FromRoute] [FromQuery] [FromBody] [FromForm] [FromHeader] [FromServices]`.
Results: `Ok` 200 · `Created` 201 · `NoContent` 204 · `BadRequest` / `ValidationProblem` 400 · `Unauthorized` 401 · `Forbid` 403 · `NotFound` 404 · `Conflict` 409 · `Problem(...)` any.
Errors: `AddProblemDetails()` + `UseExceptionHandler()` → RFC 7807 JSON.

### Minimal API equivalent
```csharp
var g = app.MapGroup("/api/documents");
g.MapGet("/{id:guid}", async (Guid id, IDocService s, CancellationToken ct) =>
    await s.GetAsync(id, ct) is { } d ? Results.Ok(d) : Results.NotFound());
```

### Validation
DataAnnotations: `[Required] [StringLength(200)] [Range(1,100)] [RegularExpression(...)] [EmailAddress]`.
Bigger rules: FluentValidation. Domain rules: in the entity/service, not the controller.

### Config + options
```csharp
builder.Services.AddOptions<StorageOptions>().Bind(config.GetSection("Storage")).ValidateOnStart();
public class X(IOptions<StorageOptions> o)    // IOptionsSnapshot = per request, IOptionsMonitor = live reload
```
Env vars override appsettings: `Storage__MaxBytes=100` (double underscore = nesting). Secrets in dev: `dotnet user-secrets`.

### Auth (sketch)
```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => { o.Authority = "..."; o.Audience = "api"; });
builder.Services.AddAuthorization(o => o.AddPolicy("CanApprove", p => p.RequireClaim("role", "reviewer")));
[Authorize(Policy = "CanApprove")]
```
Resource-based (user belongs to this project?): `IAuthorizationService.AuthorizeAsync(User, doc, "Edit")`.

**This demo uses cookie auth** (same-origin SPA, so no token in JS):
```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o => {
    o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Strict;
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; }; // API: 401, not 302
});
await HttpContext.SignInAsync(scheme, new ClaimsPrincipal(identity));   // AuthController.Login
```
Cookie vs JWT: cookie = HttpOnly (XSS can't steal it), browser sends it automatically, needs SameSite/CSRF care. JWT = for other origins, mobile, service-to-service; store carefully.
Password compare: hash both, `CryptographicOperations.FixedTimeEquals` (no timing leak). Login rate limit: `AddRateLimiter` + `[EnableRateLimiting("login")]`.
Angular side: `HttpInterceptorFn` — on 401 set `user` signal to null → shell shows the login form. Call `inject()` at the top of the interceptor, not inside `catchError`.

### File upload essentials (this repo does all of these)
1. Bound size: Kestrel `MaxRequestBodySize`, `FormOptions.MultipartBodyLengthLimit`, reverse proxy limit.
2. Allowlist extensions. Check magic bytes. Ignore client Content-Type.
3. Store under random name outside `wwwroot`. Keep original name in DB only.
4. Stream to disk/blob. Never `ReadAllBytes` on user input. Hash while streaming.
5. Serve with `nosniff` + `Content-Disposition`. Malware scan before release.
6. Huge files: chunked/resumable upload (tus) or presigned URL direct to blob.

### Logging
```csharp
log.LogInformation("Uploaded {DocId} for {Project}", id, code);   // structured. No string interpolation.
```

---

## 7. EF Core

```csharp
public class AppDbContext(DbContextOptions<AppDbContext> o) : DbContext(o)
{
    public DbSet<Document> Documents => Set<Document>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Document>().HasIndex(d => d.ProjectId);
        b.Entity<Document>().HasQueryFilter(d => d.TenantId == _tenant.Id);   // multi-tenant
        b.Entity<Project>().HasMany(p => p.Documents).WithOne(d => d.Project).HasForeignKey(d => d.ProjectId);
    }
}
```

| Need | Do |
| --- | --- |
| Read-only list | `AsNoTracking()` |
| Related data | `.Include(p => p.Documents)` or project with `Select` |
| Avoid N+1 | project in one query, no lazy loading in loops |
| Only some columns | `Select(x => new Dto(...))` |
| Bulk update/delete | `ExecuteUpdateAsync` / `ExecuteDeleteAsync` (no load) |
| Transaction | `await using var tx = await db.Database.BeginTransactionAsync();` |
| Concurrency | `[Timestamp] byte[] RowVersion` → `DbUpdateConcurrencyException` |
| See SQL | `query.ToQueryString()` or log `Microsoft.EntityFrameworkCore.Database.Command` |
| Raw SQL | `FromSql($"... {param}")` (parameterised. Safe.) |

Migrations: `dotnet ef migrations add X` → review generated code → `dotnet ef database update`. Prod: `dotnet ef migrations script --idempotent`.

---

## 8. Testing (xUnit)

```csharp
public class SvcTests
{
    [Fact] public void Adds() => Assert.Equal(4, Calc.Add(2, 2));
    [Theory, InlineData(1, 2, 3), InlineData(0, 0, 0)]
    public void AddsMany(int a, int b, int r) => Assert.Equal(r, Calc.Add(a, b));
}
```
- Mocks: NSubstitute (`Substitute.For<IFoo>()`) or Moq.
- Integration: `WebApplicationFactory<Program>` + `client.GetAsync("/api/...")`. Real DB via Testcontainers.
- EF tests: real SQL Server (Testcontainers) for anything SQL-specific. Never the InMemory provider (it lies about SQL behaviour).
- Time: inject `TimeProvider`. Tests use `FakeTimeProvider`.

---

## 9. Angular CLI

```bash
npm i -g @angular/cli      # or use npx ng
ng new app --style=css --routing --ssr=false
ng serve                   # :4200
ng g c features/foo        # component
ng g s core/foo            # service
ng g pipe shared/bytes
ng g guard core/auth
ng build                   # prod by default → dist/
ng test
ng update @angular/core @angular/cli
```

---

## 10. Angular (v17+ modern style)

### Component (standalone, signals)
```ts
@Component({
  selector: 'app-doc-card',
  imports: [DatePipe],
  template: `
    <h3>{{ doc().title }}</h3>
    @if (doc().status === 'Draft') { <button (click)="submit.emit(doc().id)">Submit</button> }
    @for (t of tags(); track t) { <span>{{ t }}</span> } @empty { <span>No tags</span> }
  `
})
export class DocCard {
  doc = input.required<SiteDocument>()      // parent → child
  tags = input<string[]>([])
  submit = output<string>()                 // child → parent
  count = signal(0)                         // writable state
  double = computed(() => this.count() * 2) // derived, cached
  constructor() { effect(() => console.log(this.count())) }  // side effects only
}
```
Parent: `<app-doc-card [doc]="d" (submit)="onSubmit($event)" />`
Two-way: `model<T>()` + `[(value)]="x"`.

### Old vs new (they may still use old)
| Old | New |
| --- | --- |
| `NgModule` | standalone components, `bootstrapApplication` |
| `*ngIf` / `*ngFor` | `@if` / `@for (x of xs; track x.id)` |
| `@Input()` / `@Output() EventEmitter` | `input()` / `output()` |
| constructor injection | `inject(Service)` |
| zone.js change detection | signals + zoneless |
| `ngOnDestroy` + Subject | `takeUntilDestroyed()` |
| `@ViewChild` | `viewChild()` |

### Service + HttpClient
```ts
@Injectable({ providedIn: 'root' })
export class DocsApi {
  private http = inject(HttpClient)
  list(page: number) { return this.http.get<Paged<Doc>>('/api/documents', { params: { page } }) }
  upload(f: File) {
    const fd = new FormData(); fd.append('file', f)
    return this.http.post<Doc>('/api/documents', fd, { reportProgress: true, observe: 'events' })
  }
}
```
Config: `provideHttpClient(withInterceptors([authInterceptor]))`.

Interceptor (add JWT):
```ts
export const authInterceptor: HttpInterceptorFn = (req, next) =>
  next(req.clone({ setHeaders: { Authorization: `Bearer ${inject(Auth).token()}` } }))
```

### RxJS you must know
| Operator | Use |
| --- | --- |
| `map`, `filter`, `tap` | transform, skip, side effect |
| `switchMap` | **search/typeahead**: cancel previous request |
| `mergeMap` | run all in parallel |
| `concatMap` | queue in order (saves) |
| `exhaustMap` | ignore clicks while busy (submit button) |
| `debounceTime(300)` | wait for typing to stop |
| `distinctUntilChanged()` | skip repeats |
| `catchError(() => of(fallback))` | handle error, keep stream alive |
| `combineLatest`, `forkJoin` | combine latest / wait for all to complete |
| `shareReplay(1)` | cache a shared HTTP result |

Signals ↔ RxJS: `toSignal(obs$)`, `toObservable(sig)`.
Always unsubscribe: `async` pipe, `toSignal`, or `takeUntilDestroyed()`. HTTP completes by itself but still cancel on destroy.

### Router
```ts
export const routes: Routes = [
  { path: 'docs', loadComponent: () => import('./docs').then(m => m.DocsPage), canActivate: [authGuard] },
  { path: 'docs/:id', component: DocDetail },
  { path: '**', redirectTo: '' }
]
// with withComponentInputBinding(): route param :id → id = input<string>()
export const authGuard: CanActivateFn = () => inject(Auth).isLoggedIn() || inject(Router).parseUrl('/login')
```
`<a routerLink="/docs" routerLinkActive="current" ariaCurrentWhenActive="page">`

### Forms
Reactive (prefer, typed, testable):
```ts
form = inject(FormBuilder).nonNullable.group({
  title: ['', [Validators.required, Validators.maxLength(200)]],
  code: ['', Validators.pattern(/^[A-Z0-9-]+$/)]
})
// <form [formGroup]="form" (ngSubmit)="save()"><input formControlName="title">
this.form.getRawValue(); this.form.controls.title.errors?.['required']
```
Template-driven: `FormsModule` + `[(ngModel)]`. Fine for tiny forms.

### Change detection
- Default: check whole tree on every event (zone.js).
- `OnPush`: only when inputs change (by reference), an event fires inside, async pipe emits, or a signal read in template changes.
- Signals + zoneless: Angular updates only what reads the signal. Mutate immutably: `list.update(xs => [...xs, x])`.

### Lifecycle (still asked)
`constructor` (DI) → `ngOnChanges` → `ngOnInit` (fetch) → `ngAfterViewInit` (DOM ready) → `ngOnDestroy` (cleanup).

---

## 11. Architecture words

- **MVC (backend):** Model = entities + services. View = JSON (or Razor). Controller = HTTP glue. This repo goes further: Domain / Application / Infrastructure / Api projects (§15). Controllers stay the C in MVC.
- **MVVM (Angular):** View = template. ViewModel = component class (signals/computed). Model = services + interfaces. Binding connects View ↔ ViewModel.
- **Layers:** Controller → Service → Repository/DbContext. Thin controllers.
- **Clean architecture:** Domain (no deps) ← Application (use cases) ← Infrastructure (EF, blob) ← API. Dependencies point inward.
- **CQRS:** separate read models (fast, denormalised, dashboards) from write models (rules). MediatR is common in .NET shops.
- **SOLID** one line each: one reason to change · extend without editing · subtypes swap cleanly · small interfaces · depend on abstractions.
- **Repository on top of EF?** EF DbContext already is unit of work + repository. Add one only for testability or to hide a complex query.

---

## 12. Likely questions → short answers

1. **Scoped vs singleton vs transient?** Table in §6. DbContext is scoped. Captive dependency bug.
2. **Why async in ASP.NET?** Frees threads during I/O → more throughput. Not faster per request.
3. **IEnumerable vs IQueryable?** §3. Filtering after `ToList` pulls whole table.
4. **N+1?** Loop does a query per item. Fix: `Include` or projection, one query.
5. **How do you secure file uploads?** §6 list.
6. **How do you handle a 2 GB BIM file?** Presigned URL straight to blob, chunked + resumable, background job extracts metadata, status on the doc.
7. **Multi-tenancy?** TenantId on rows + EF global query filter + tenant from token claim + tests that prove cross-tenant reads fail. Or DB-per-tenant for high security (defence) clients.
8. **Observable vs Promise?** Observable: lazy, many values, cancellable, operators. Promise: eager, one value.
9. **switchMap vs mergeMap vs concatMap vs exhaustMap?** §10 table.
10. **Signals vs RxJS?** Signals = synchronous state + derived state in UI. RxJS = async streams, events, time (debounce, retry).
11. **OnPush?** §10. Fewer checks. Needs immutable updates.
12. **How do you deploy?** This repo: push → GitHub Actions runs .NET + Angular tests → SSH to VPS → `podman build` multi-stage image tagged by commit → `podman run` on loopback → `/healthz` (checks DB) → nginx reload. Rollback = run the previous commit tag.
13. **Performance problem in prod?** Measure first: logs, traces, `ToQueryString`, DB query plan, dotnet-counters/dotnet-trace. Fix the real bottleneck. Benchmark (BenchmarkDotNet).
14. **REST status codes for validation vs conflict?** 400 invalid input. 409 valid input, wrong state (e.g. approve a draft). 422 sometimes used.
15. **How would you add an audit log?** EF `SaveChanges` interceptor writes an `AuditEntry` per changed entity (user, time, old/new) in the same transaction. Append-only table.

---

## 13. Live-coding recipes (walk through this repo)

**Add an endpoint: "documents uploaded per day, last 14 days":**
1. Contract: `record DayCount(DateOnly Day, int Count)` in Application.
2. Port: add `Task<IReadOnlyList<DayCount>> UploadsPerDayAsync(int days, CancellationToken ct)` to `IDocumentRepository`.
3. Infrastructure: `db.Documents.Where(d => d.UploadedAtUtc >= since).GroupBy(d => d.UploadedAtUtc.Date).Select(g => new { g.Key, Count = g.Count() })`, then fill missing days in memory.
4. Service method → controller `[HttpGet("per-day")]` → integration test → Angular `DocumentsApi` method + store signal.

**Add a field (e.g. `Revision`):** domain property + guard → `DocumentConfiguration` → `dotnet ef migrations add AddRevision` → DTO → TS model → upload form → tile/grid. One constant for its max length (DRY).

**Talk while coding:** say the plan, write the smallest version, run it, then harden (validation, limits, errors, tests).

---

## 14. This repo's flow (one breath)

Angular `UploadDialog` pre-checks files with rules from `GET /upload-rules` → `DocumentsStore.upload()` queues files with `concatMap` and tracks progress (XHR backend; `withFetch()` cannot report upload progress) → `DocumentsController.Upload` adapts `IFormFile` to `UploadDocumentCommand` (Application never sees HTTP) → `DocumentService` checks title, reads 16 header bytes, rewinds, asks `IUploadPolicy` (allowlist + magic bytes) → `IFileStore.SaveAsync` streams to `yyyy/MM/{guid}.pdf`, hashes on the way, atomic rename → `Document.Create` guards invariants → repository `Add` + `SaveChanges` (file deleted if the DB write fails) → `Result<DocumentDto>` → `ResultHttpExtensions` maps to 201 or ProblemDetails → store `refresh()` reloads list + summary.

## 15. Layers in one minute (say this out loud)

- **Domain**: `Document` aggregate. Private setters. `Create()` guards invariants. `TryChangeStatus()` owns the workflow. Zero dependencies.
- **Application**: use cases + ports. `DocumentService` depends on `IDocumentRepository`, `IFileStore`, `IUploadPolicy`, `TimeProvider`: all interfaces, so unit tests use fakes, not mocks or a DB.
- **Infrastructure**: EF Core SQL Server, `IEntityTypeConfiguration`, migrations, `LocalFileStore`, `DatabaseMigrator` (bounded retry).
- **Api**: controllers adapt HTTP ↔ commands. One result → HTTP mapper. `Program.cs` is the composition root.
- **Expected failures** (bad file, wrong status) = `Result` values. **Unexpected** (DB down) = exceptions → `UseExceptionHandler` → 500 ProblemDetails.
- **Why the DTO carries `allowedNextStatuses`**: the UI never re-implements the workflow. One rule, one place.

## 16. SQL Server notes

- "Open source SQL Server" does not exist. Free options: **Express** (free in prod, size + memory caps) and **Developer** (all features, not for prod). Linux container: `mcr.microsoft.com/mssql/server`, set `MSSQL_PID=Express`.
- EF types used here: `nvarchar(200)` title, `varchar(260)` path (ASCII, smaller), `char(64)` SHA-256, `datetime2(3)`, enums stored as `varchar(20)` strings (readable in SQL, safe to reorder).
- `Guid.CreateVersion7()` ids: time-ordered, fewer page splits than random GUIDs on a clustered PK.
- Indexes: `(Category, UploadedAtUtc)` serves folder + newest-first; unique `StoragePath`.
- Search uses `Contains` → `LIKE '%x%'`: parameterised (no injection) but not index-friendly. At scale: Full-Text Search.
- Connection resilience: `EnableRetryOnFailure(5)`. Startup migration: bounded retry while the container boots.
- Useful: `query.ToQueryString()`, `SET STATISTICS IO ON`, execution plans in Azure Data Studio / SSMS.

## 17. Testing pyramid here

| Level | Tool | What |
| --- | --- | --- |
| Unit (.NET) | xUnit + fakes + `FakeTimeProvider` | domain rules, policy, service orchestration, file store, path traversal |
| Integration | `WebApplicationFactory<Program>` + SQL Server (Testcontainers or env var) | HTTP → DB → disk, 400/404/409, health |
| Unit (Angular) | Vitest + `TestBed` + `HttpTestingController` | API params, store state + upload queue, components render server rules |

Run everything with only Podman: `./scripts/test.sh`.
