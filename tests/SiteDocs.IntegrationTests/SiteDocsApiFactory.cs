using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SiteDocs.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace SiteDocs.IntegrationTests;

/// <summary>
/// Boots the real API against a real SQL Server and a temp upload folder.
/// SQL Server source:
///   1. SITEDOCS_TEST_SQL env var (connection string to an existing server), or
///   2. a throwaway Testcontainers SQL Server (needs Docker or the Podman socket).
/// Each factory gets its own database, so test classes never share state.
/// </summary>
public sealed class SiteDocsApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string Image = "mcr.microsoft.com/mssql/server:2022-latest";
    private MsSqlContainer? _container;
    private string _connectionString = "";

    public const string Username = "test-user";
    public const string Password = "test-password";

    public string StorageRoot { get; } = Path.Combine(Path.GetTempPath(), "sitedocs-it", Guid.NewGuid().ToString("N"));

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("SITEDOCS_TEST_SQL");
        if (string.IsNullOrWhiteSpace(server))
        {
            _container = new MsSqlBuilder(Image).Build();
            await _container.StartAsync();
            server = _container.GetConnectionString();
        }

        _connectionString = new SqlConnectionStringBuilder(server)
        {
            InitialCatalog = $"SiteDocs_Test_{Guid.NewGuid():N}",
            TrustServerCertificate = true,
        }.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("Storage:RootPath", StorageRoot);
        builder.UseSetting("Auth:Username", Username);
        builder.UseSetting("Auth:Password", Password);
        builder.UseSetting("Uploads:MaxBytes", (1024 * 1024).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>A client that has signed in; its cookie container keeps the auth cookie.</summary>
    public async Task<HttpClient> CreateSignedInClientAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username = Username, password = Password });
        response.EnsureSuccessStatusCode();
        return client;
    }

    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await WithDbAsync(db => db.Database.EnsureDeletedAsync());
        await DisposeAsync();
        if (_container is not null) await _container.DisposeAsync();
        if (Directory.Exists(StorageRoot)) Directory.Delete(StorageRoot, recursive: true);
    }
}
