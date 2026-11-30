using System.Diagnostics;
using System.Text.Json;
using Master.Configuration.Abstractions;
using Master.Configuration.Core;
using Master.Configuration.Json;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 注册基于 JSON 的配置服务（Keyed 单例）
    /// </summary>
    public static IServiceCollection AddMasterJsonConfigurationServices(this IServiceCollection services, string key = "json", JsonConfigurationStoreOption? options = default)
    {
        //读取配置文件
        services.AddKeyedSingleton<IConfigurationStore, JsonConfigurationStore>(key, (key, sp) => new JsonConfigurationStore(options));

        // 注册 ConfigurationService 时，通过工厂委托手动解析对应 key 的 IConfigurationStore
        services.AddKeyedSingleton<IConfigurationService>(key, (sp, key) =>
        {
            var store = sp.GetRequiredKeyedService<IConfigurationStore>(key);
            return new ConfigurationService(store);
        });
        return services;
    }



}
