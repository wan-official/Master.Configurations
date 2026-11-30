using Master.Configuration.Abstractions;
using Master.Configuration.Core;
using Master.Configuration.Yaml;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// 为 YAML 配置服务提供依赖注入注册扩展。
/// </summary>
public static class YamlServiceCollectionExtensions
{
    /// <summary>
    /// 注册基于 YAML 文件的 Keyed 配置服务。
    /// </summary>
    /// <param name="services">服务集合。</param>
    /// <param name="key">用于解析配置服务和存储的键，默认为 <c>yaml</c>。</param>
    /// <param name="options">YAML 存储选项。</param>
    /// <returns>传入的服务集合。</returns>
    public static IServiceCollection AddMasterYamlConfigurationServices(
        this IServiceCollection services,
        string key = "yaml",
        YamlConfigurationStoreOption? options = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        services.AddKeyedSingleton<IConfigurationStore, YamlConfigurationStore>(
            key,
            (_, _) => new YamlConfigurationStore(options));

        services.AddKeyedSingleton<IConfigurationService>(
            key,
            (serviceProvider, serviceKey) =>
            {
                var store = serviceProvider.GetRequiredKeyedService<IConfigurationStore>(serviceKey);
                return new ConfigurationService(store);
            });

        return services;
    }
}
