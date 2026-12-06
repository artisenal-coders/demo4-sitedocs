using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SiteDocs.Application.Abstractions;
using SiteDocs.Infrastructure.Persistence;
using SiteDocs.Infrastructure.Storage;

namespace SiteDocs.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not set.");

        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString, sql =>
            sql.EnableRetryOnFailure(maxRetryCount: 5))); // bounded retry for transient faults

        services.AddOptions<StorageOptions>()
            .Bind(config.GetSection(StorageOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IDocumentRepository, DocumentRepository>(); // scoped: wraps the scoped DbContext
        services.AddSingleton<IFileStore, LocalFileStore>();           // stateless, thread-safe
        services.AddHostedService<DatabaseMigrator>();

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");
        return services;
    }
}
