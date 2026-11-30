using Master.Configuration.Abstractions;
using Master.Configuration.Json;
using Master.Configuration.Yaml;
using Master.Configurations.Test.Models;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
var configurationRoot = Path.Join(AppContext.BaseDirectory, "configs");

services.AddMasterJsonConfigurationServices(
    key: "json",
    options: new JsonConfigurationStoreOption
    {
        BaseDirectory = Path.Join(configurationRoot, "json")
    });
services.AddMasterYamlConfigurationServices(
    key: "yaml",
    options: new YamlConfigurationStoreOption
    {
        BaseDirectory = Path.Join(configurationRoot, "yaml")
    });

using var serviceProvider = services.BuildServiceProvider();
var jsonService = serviceProvider.GetRequiredKeyedService<IConfigurationService>("json");
var yamlService = serviceProvider.GetRequiredKeyedService<IConfigurationService>("yaml");

var jsonOption = jsonService.Get<TestOption>();
Console.WriteLine($"JSON: Name={jsonOption.Name}, Value={jsonOption.Value}");

using var subscription = yamlService.OnChange<TestOption>(option =>
    Console.WriteLine($"YAML 配置变更: Name={option.Name}, Value={option.Value}"));

var saved = yamlService.Save<TestOption>(option =>
{
    option.Name = "NewName";
    option.Value = "NewValue";
});

var yamlOption = yamlService.Get<TestOption>();
Console.WriteLine(
    $"YAML 保存结果={saved}, Name={yamlOption.Name}, Value={yamlOption.Value}");
