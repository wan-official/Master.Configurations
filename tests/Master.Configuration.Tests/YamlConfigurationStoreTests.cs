using System.Reflection;
using System.Text;
using Master.Configuration.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Master.Configuration.Tests;

[TestClass]
public sealed class YamlConfigurationStoreTests
{
    private string _rootDirectory = null!;
    private string _baseDirectory = null!;

    [TestInitialize]
    public void 初始化测试目录()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            nameof(YamlConfigurationStoreTests),
            Path.GetRandomFileName());
        _baseDirectory = Path.Combine(_rootDirectory, "configs");
        Directory.CreateDirectory(_baseDirectory);
    }

    [TestCleanup]
    public void 清理测试目录()
    {
        if (Directory.Exists(_rootDirectory))
        {
            Directory.Delete(_rootDirectory, recursive: true);
        }
    }

    [TestMethod(DisplayName = "同步保存和读取 YAML 应保留完整配置数据")]
    public void 同步保存和读取应保留完整配置数据()
    {
        var store = CreateStore();
        var expected = CreateConfiguration();

        store.Save(expected);

        var filePath = Path.Combine(_baseDirectory, $"{nameof(TestConfiguration)}.yaml");
        Assert.IsTrue(File.Exists(filePath));

        var actual = store.Load<TestConfiguration>(createIfNotExists: false);
        AssertConfiguration(expected, actual);

        var bytes = File.ReadAllBytes(filePath);
        var content = Encoding.UTF8.GetString(bytes);
        StringAssert.Contains(content, "配置中心");
        Assert.IsFalse(
            bytes.Length >= 3
            && bytes[0] == 0xEF
            && bytes[1] == 0xBB
            && bytes[2] == 0xBF);
    }

    [TestMethod(DisplayName = "配置说明特性应生成 YAML 文件注释")]
    public void 配置说明特性应生成Yaml文件注释()
    {
        var store = CreateStore();
        var relativePath = "descriptions.yaml";

        store.Save(new TestConfiguration { Name = "first", Count = 1 }, relativePath);
        store.Save(new TestConfiguration { Name = "second", Count = 2 }, relativePath);

        var content = File.ReadAllText(Path.Combine(_baseDirectory, relativePath))
            .ReplaceLineEndings("\n");
        StringAssert.StartsWith(content, "# 测试配置\n");
        StringAssert.Contains(content, "# 配置名称\nName: second");
        StringAssert.Contains(content, "# 配置数量\nCount: 2");
        Assert.AreEqual(
            1,
            content.Split("# 配置名称", StringSplitOptions.None).Length - 1);
    }

    [TestMethod(DisplayName = "YAML 显式说明应优先且保留别名元数据")]
    public void Yaml显式说明应优先且保留别名元数据()
    {
        var store = CreateStore();
        var relativePath = "description-override.yaml";

        store.Save(
            new YamlDescriptionOverrideConfiguration
            {
                ExplicitDescription = "first",
                AliasOnly = "second"
            },
            relativePath);

        var content = File.ReadAllText(Path.Combine(_baseDirectory, relativePath))
            .ReplaceLineEndings("\n");
        StringAssert.Contains(content, "# YAML 显式说明\nyaml-value: first");
        StringAssert.Contains(content, "# 保留的格式无关说明\naliased-value: second");
        Assert.IsFalse(content.Contains("格式无关说明\nyaml-value", StringComparison.Ordinal));
    }

    [TestMethod(DisplayName = "异步保存读取删除应支持相对 yml 路径")]
    public async Task 异步保存读取删除应支持相对Yml路径()
    {
        var store = CreateStore();
        var relativePath = Path.Combine("devices", "secondary.yml");
        var expected = CreateConfiguration();

        await store.SaveAsync(expected, relativePath);

        Assert.IsTrue(await store.ExistsAsync<TestConfiguration>(relativePath));
        var actual = await store.LoadAsync<TestConfiguration>(
            createIfNotExists: false,
            relativePath);
        AssertConfiguration(expected, actual);

        await store.DeleteAsync<TestConfiguration>(relativePath);
        Assert.IsFalse(await store.ExistsAsync<TestConfiguration>(relativePath));
        await store.DeleteAsync<TestConfiguration>(relativePath);
    }

    [TestMethod(DisplayName = "缺失文件时应遵守 createIfNotExists 参数")]
    public void 缺失文件时应遵守创建参数()
    {
        var store = CreateStore();
        var uncreatedPath = "missing.yaml";
        var createdPath = "created.yaml";

        var notCreated = store.Load<TestConfiguration>(
            createIfNotExists: false,
            uncreatedPath);

        Assert.IsNotNull(notCreated);
        Assert.IsFalse(File.Exists(Path.Combine(_baseDirectory, uncreatedPath)));

        var created = store.Load<TestConfiguration>(
            createIfNotExists: true,
            createdPath);

        Assert.IsNotNull(created);
        Assert.IsTrue(File.Exists(Path.Combine(_baseDirectory, createdPath)));
    }

    [TestMethod(DisplayName = "配置特性应确定默认 YAML 文件位置")]
    public void 配置特性应确定默认文件位置()
    {
        var store = CreateStore();

        store.Save(new AttributedTestConfiguration { Value = "from-attribute" });

        var filePath = Path.Combine(_baseDirectory, "named", "application.yaml");
        Assert.IsTrue(File.Exists(filePath));
        Assert.AreEqual(
            "from-attribute",
            store.Load<AttributedTestConfiguration>(createIfNotExists: false).Value);
    }

    [TestMethod(DisplayName = "绝对路径应直接用于 YAML 存储")]
    public void 绝对路径应直接用于存储()
    {
        var store = CreateStore();
        var absolutePath = Path.Combine(_rootDirectory, "standalone", "settings.yaml");
        var expected = CreateConfiguration();

        store.Save(expected, absolutePath);

        Assert.IsTrue(File.Exists(absolutePath));
        var actual = store.Load<TestConfiguration>(
            createIfNotExists: false,
            absolutePath);
        AssertConfiguration(expected, actual);
    }

    [TestMethod(DisplayName = "默认反序列化器应忽略未知 YAML 属性")]
    public void 默认反序列化器应忽略未知属性()
    {
        var store = CreateStore();
        var filePath = Path.Combine(_baseDirectory, "external.yaml");
        File.WriteAllText(
            filePath,
            "Name: 外部配置\nUnknownField: 123\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        var actual = store.Load<TestConfiguration>(
            createIfNotExists: false,
            "external.yaml");

        Assert.AreEqual("外部配置", actual.Name);
    }

    [TestMethod(DisplayName = "YAML 序列化器和反序列化器应支持自定义命名规则")]
    public void 序列化器和反序列化器应支持自定义命名规则()
    {
        var options = new YamlConfigurationStoreOption
        {
            BaseDirectory = _baseDirectory,
            Serializer = YamlConfigurationStoreOption.CreateSerializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build(),
            Deserializer = new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .IgnoreUnmatchedProperties()
                .Build()
        };
        var store = new YamlConfigurationStore(options);
        var relativePath = "camel-case.yaml";

        store.Save(new TestConfiguration { Name = "camel" }, relativePath);

        var content = File.ReadAllText(Path.Combine(_baseDirectory, relativePath))
            .ReplaceLineEndings("\n");
        StringAssert.Contains(content, "# 配置名称\nname: camel");
        StringAssert.Contains(content, "name: camel");
        Assert.AreEqual(
            "camel",
            store.Load<TestConfiguration>(false, relativePath).Name);
    }

    [TestMethod(DisplayName = "非法 YAML 应将解析异常返回给调用方")]
    public void 非法Yaml应返回解析异常()
    {
        var store = CreateStore();
        File.WriteAllText(
            Path.Combine(_baseDirectory, "invalid.yaml"),
            "Name: [未闭合\n");

        Assert.Throws<YamlException>(() =>
            store.Load<TestConfiguration>(false, "invalid.yaml"));
    }

    [TestMethod(DisplayName = "异步写入失败时应保留原配置并清理临时文件")]
    public async Task 异步写入失败时应保留原配置并清理临时文件()
    {
        var store = CreateStore();
        var relativePath = "atomic.yaml";
        store.Save(
            new ThrowingTestConfiguration { Value = "before" },
            relativePath);
        var filePath = Path.Combine(_baseDirectory, relativePath);
        var originalContent = File.ReadAllBytes(filePath);

        var exception = await Assert.ThrowsAsync<TargetInvocationException>(() =>
            store.SaveAsync(
                new ThrowingTestConfiguration
                {
                    ThrowOnRead = true,
                    Value = "after"
                },
                relativePath));

        Assert.IsInstanceOfType<InvalidOperationException>(exception.InnerException);
        CollectionAssert.AreEqual(originalContent, File.ReadAllBytes(filePath));
        Assert.AreEqual(
            0,
            Directory.EnumerateFiles(_baseDirectory, "*.tmp", SearchOption.AllDirectories).Count());
    }

    private YamlConfigurationStore CreateStore()
    {
        return new YamlConfigurationStore(
            new YamlConfigurationStoreOption
            {
                BaseDirectory = _baseDirectory
            });
    }

    private static TestConfiguration CreateConfiguration()
    {
        return new TestConfiguration
        {
            Name = "配置中心",
            Count = 42,
            Ratio = 12.5,
            Enabled = true,
            Environment = TestEnvironment.Production,
            Tags = ["主站", "备用"],
            Endpoint = new TestEndpoint
            {
                Address = "https://example.test/config"
            },
            Description = "中文内容"
        };
    }

    private static void AssertConfiguration(
        TestConfiguration expected,
        TestConfiguration actual)
    {
        Assert.AreEqual(expected.Name, actual.Name);
        Assert.AreEqual(expected.Count, actual.Count);
        Assert.AreEqual(expected.Ratio, actual.Ratio);
        Assert.AreEqual(expected.Enabled, actual.Enabled);
        Assert.AreEqual(expected.Environment, actual.Environment);
        CollectionAssert.AreEqual(expected.Tags, actual.Tags);
        Assert.AreEqual(expected.Endpoint.Address, actual.Endpoint.Address);
        Assert.AreEqual(expected.Description, actual.Description);
    }
}
