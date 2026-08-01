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
    public static IServiceCollection AddMasterJsonConfigurationServices(this IServiceCollection services, string key = "json")
    {
        //读取配置文件
        string optionsPath = Path.Combine(AppContext.BaseDirectory, "configs", "PlatformConfigs", "JsonConfigurationStoreOption.json");
        JsonConfigurationStoreOption? options = null;
        try
        {
            if (File.Exists(optionsPath))
            {
                options = JsonSerializer.Deserialize<JsonConfigurationStoreOption>(File.ReadAllText(optionsPath));
            }
            else
            {
               
                 Trace.TraceWarning($"未找到JsonConfigurationStoreOption文件:{optionsPath},使用默认配置");
            }
        }
        catch (Exception ex)
        {
            Trace.TraceError($"读取JsonConfigurationStoreOption文件时发生错误:{ex.Message}");

        }
        services.AddKeyedSingleton<IConfigurationStore, JsonConfigurationStore>(key, (key,sp) => new JsonConfigurationStore(options));
    
        // 注册 ConfigurationService 时，通过工厂委托手动解析对应 key 的 IConfigurationStore
        services.AddKeyedSingleton<IConfigurationService>(key, (sp, key) =>
        {
            var store = sp.GetRequiredKeyedService<IConfigurationStore>(key);
            return new ConfigurationService(store);
        });
        return services;
    }


    /// <summary>
    /// 注册基于 JSON 的配置服务（Keyed 单例）
    /// </summary>
    public static IServiceCollection AddMasterJsonConfigurationServices(this IServiceCollection services, JsonConfigurationStoreOption? options, string key = "json")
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
