using Master.Configuration.Abstractions;
using Master.Configuration.Core;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{


    public static IServiceCollection AddMasterConfigurationCore(this IServiceCollection services, string key)
    {
        services.AddKeyedSingleton<IConfigurationCache, ConfigurationCache>(key);
        services.AddKeyedSingleton<IConfigurationService, ConfigurationService>(key);
        return services;
    }
}
