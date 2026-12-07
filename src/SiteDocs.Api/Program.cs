using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using SiteDocs.Api.Controllers;
using SiteDocs.Application;
using SiteDocs.Application.Uploads;
using SiteDocs.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the only place that knows every layer.
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// Bound request size at every layer (nginx has its own limit too).
var maxUpload = builder.Configuration.GetSection(UploadOptions.Section).Get<UploadOptions>()?.MaxBytes
    ?? new UploadOptions().MaxBytes;
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxUpload);
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = maxUpload + 64 * 1024);

// Login: one HttpOnly cookie. API calls get 401/403, never a redirect to a login page.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "sitedocs.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;              // with JSON-only APIs this blocks CSRF
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // https behind nginx (X-Forwarded-Proto)
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

// Bound password guessing: 10 login attempts per client IP per minute, no queue.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthController.LoginRateLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear(); // nginx reaches us over loopback/podman NAT; port is bound to 127.0.0.1 only
    o.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.XContentTypeOptions = "nosniff";
    await next();
});

if (app.Environment.IsDevelopment()) app.MapOpenApi(); // GET /openapi/v1.json

app.UseDefaultFiles();
app.UseStaticFiles();                 // Angular build is copied into wwwroot (public: it holds no data)
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapHealthChecks("/healthz");
app.MapFallbackToFile("index.html");

await app.RunAsync();

public partial class Program; // lets WebApplicationFactory<Program> find the entry point
