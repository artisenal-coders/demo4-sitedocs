using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SiteDocs.Infrastructure.Persistence;

/// <summary>
/// Applies EF migrations at startup. SQL Server can take a while to accept connections
/// after its container starts, so retry with a hard cap: never loop forever.
/// </summary>
internal sealed partial class DatabaseMigrator(IServiceScopeFactory scopes, ILogger<DatabaseMigrator> logger) : IHostedService
{
    private readonly ILogger _logger = logger;
    private const int MaxAttempts = 20;
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(3);

    public async Task StartAsync(CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync(ct);
                LogMigrated(attempt);
                return;
            }
            catch (SqlException ex) when (attempt < MaxAttempts)
            {
                LogNotReady(attempt, MaxAttempts, ex.Message);
                await Task.Delay(Delay, ct);
            }
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    // Source-generated logging: no boxing or string formatting when the level is off.
    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrated (attempt {Attempt})")]
    private partial void LogMigrated(int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database not ready (attempt {Attempt}/{Max}): {Reason}")]
    private partial void LogNotReady(int attempt, int max, string reason);
}
