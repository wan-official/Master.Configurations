using Master.Configuration.Abstractions;
using Master.Configuration.Json;
using Master.Configuration.Xml;
using Master.Configuration.Yaml;
using Microsoft.Extensions.DependencyInjection;

namespace Master.Configuration.Tests;

[TestClass]
public sealed class ConfigurationStoreIntegrationTests
{
    private string _rootDirectory = null!;

    [TestInitialize]
    public void 初始化测试目录()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            nameof(ConfigurationStoreIntegrationTests),
            Path.GetRandomFileName());
        Directory.CreateDirectory(_rootDirectory);
    }

    [TestCleanup]
    public void 清理测试目录()
    {
        if (Directory.Exists(_rootDirectory))
        {
            Directory.Delete(_rootDirectory, recursive: true);
        }
    }

    [TestMethod(DisplayName = "JSON 相对路径应基于配置目录解析")]
    public async Task Json相对路径应基于配置目录解析()
    {
        var baseDirectory = Path.Combine(_rootDirectory, "json");
        var store = new JsonConfigurationStore(
            new JsonConfigurationStoreOption
            {
                BaseDirectory = baseDirectory
            });
        var relativePath = Path.Combine("devices", "device-a.json");

        store.Save(
            new TestConfiguration
            {
                Name = "JSON",
                Count = 7
            },
            relativePath);

        var filePath = Path.Combine(baseDirectory, relativePath);
        Assert.IsTrue(File.Exists(filePath));
        Assert.IsTrue(await store.ExistsAsync<TestConfiguration>(relativePath));

        var actual = store.Load<TestConfiguration>(false, relativePath);
        Assert.AreEqual("JSON", actual.Name);
        Assert.AreEqual(7, actual.Count);
    }

    [TestMethod(DisplayName = "Keyed DI 应同时支持 JSON、XML 和 YAML 配置服务")]
    public void Keyed依赖注入应同时支持JsonXml和Yaml()
    {
        var jsonDirectory = Path.Combine(_rootDirectory, "json");
        var xmlDirectory = Path.Combine(_rootDirectory, "xml");
        var yamlDirectory = Path.Combine(_rootDirectory, "yaml");
        var services = new ServiceCollection();
        services.AddMasterJsonConfigurationServices(
            key: "json",
            options: new JsonConfigurationStoreOption
            {
                BaseDirectory = jsonDirectory
            });
        services.AddMasterYamlConfigurationServices(
            key: "yaml",
            options: new YamlConfigurationStoreOption
            {
                BaseDirectory = yamlDirectory
            });
        services.AddMasterXmlConfigurationServices(
            key: "xml",
            options: new XmlConfigurationStoreOption
            {
                BaseDirectory = xmlDirectory
            });

        using var serviceProvider = services.BuildServiceProvider();
        var jsonService = serviceProvider.GetRequiredKeyedService<IConfigurationService>("json");
        var xmlService = serviceProvider.GetRequiredKeyedService<IConfigurationService>("xml");
        var yamlService = serviceProvider.GetRequiredKeyedService<IConfigurationService>("yaml");

        Assert.IsTrue(jsonService.Save<TestConfiguration>(option =>
        {
            option.Name = "JSON";
            option.Count = 1;
        }));
        Assert.IsTrue(yamlService.Save<TestConfiguration>(option =>
        {
            option.Name = "YAML";
            option.Count = 2;
        }));
        Assert.IsTrue(xmlService.Save<TestConfiguration>(option =>
        {
            option.Name = "XML";
            option.Count = 3;
        }));

        var jsonFilePath = Path.Combine(jsonDirectory, $"{nameof(TestConfiguration)}.json");
        var xmlFilePath = Path.Combine(xmlDirectory, $"{nameof(TestConfiguration)}.xml");
        var yamlFilePath = Path.Combine(yamlDirectory, $"{nameof(TestConfiguration)}.yaml");
        Assert.IsTrue(File.Exists(jsonFilePath));
        Assert.IsTrue(File.Exists(xmlFilePath));
        Assert.IsTrue(File.Exists(yamlFilePath));
        StringAssert.StartsWith(File.ReadAllText(jsonFilePath).TrimStart(), "{");
        StringAssert.Contains(File.ReadAllText(xmlFilePath), "<Name>XML</Name>");
        StringAssert.Contains(File.ReadAllText(yamlFilePath), "Name: YAML");
    }
}
