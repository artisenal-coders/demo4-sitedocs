using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SiteDocs.Application.Abstractions;
using SiteDocs.Application.Documents;
using SiteDocs.Application.Uploads;

namespace SiteDocs.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<UploadOptions>()
            .Bind(config.GetSection(UploadOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);   // tests can swap in a fake clock
        services.AddSingleton<IUploadPolicy, UploadPolicy>();   // stateless
        services.AddScoped<IDocumentService, DocumentService>(); // uses the scoped repository
        return services;
    }
}
