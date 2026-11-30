using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Master.Configuration.Xml;

namespace Master.Configuration.Tests;

[TestClass]
public sealed class XmlConfigurationStoreTests
{
    private string _rootDirectory = null!;
    private string _baseDirectory = null!;

    [TestInitialize]
    public void 初始化测试目录()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            nameof(XmlConfigurationStoreTests),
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

    [TestMethod(DisplayName = "同步保存和读取 XML 应保留完整配置数据")]
    public void 同步保存和读取应保留完整配置数据()
    {
        var store = CreateStore();
        var expected = CreateConfiguration();

        store.Save(expected);

        var filePath = Path.Combine(_baseDirectory, $"{nameof(TestConfiguration)}.xml");
        Assert.IsTrue(File.Exists(filePath));

        var actual = store.Load<TestConfiguration>(
            createIfNotExists: false);
        AssertConfiguration(expected, actual);

        var bytes = File.ReadAllBytes(filePath);
        var content = Encoding.UTF8.GetString(bytes);
        StringAssert.Contains(content, "<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        StringAssert.Contains(content, "<Name>配置中心</Name>");
        StringAssert.Contains(content, "<!-- 配置名称 -->");
        StringAssert.Contains(content, "<!-- 配置数量 -->");
        Assert.IsFalse(content.Contains("xmlns:xsi", StringComparison.Ordinal));
        Assert.IsFalse(
            bytes.Length >= 3
            && bytes[0] == 0xEF
            && bytes[1] == 0xBB
            && bytes[2] == 0xBF);
    }

    [TestMethod(DisplayName = "异步保存读取删除应支持相对 XML 路径")]
    public async Task 异步保存读取删除应支持相对Xml路径()
    {
        var store = CreateStore();
        var relativePath = Path.Combine("devices", "secondary.xml");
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

    [TestMethod(DisplayName = "XML 映射和通用说明应生成预期元素与注释")]
    public void Xml映射和通用说明应生成预期元素与注释()
    {
        var store = CreateStore();
        store.Save(
            new XmlMappedConfiguration
            {
                Name = "主站",
                Enabled = true,
                Endpoints =
                [
                    new XmlEndpointConfiguration
                    {
                        Address = "https://example.test",
                        TimeoutSeconds = 30
                    }
                ],
                Ignored = "not-written"
            });

        var filePath = Path.Combine(_baseDirectory, "named", "xml-settings.xml");
        var content = File.ReadAllText(filePath).ReplaceLineEndings("\n");
        var document = XDocument.Parse(content);
        var root = document.Root!;

        Assert.AreEqual("application-settings", root.Name.LocalName);
        Assert.AreEqual(
            "urn:master:configuration:test",
            root.Name.NamespaceName);
        Assert.AreEqual("true", root.Attribute("enabled")!.Value);
        Assert.AreEqual("主站", root.Element("display-name")!.Value);
        Assert.IsNull(root.Element("Ignored"));
        StringAssert.Contains(content, "<!-- XML 特性配置 -->");
        StringAssert.Contains(content, "<!-- 配置名称 -->\n  <display-name");
        StringAssert.Contains(content, "<!-- 是否启用 -->\n<application-settings");
        StringAssert.Contains(content, "<!-- 服务端点列表 -->\n  <endpoints");
        StringAssert.Contains(content, "<!-- XML 服务端点 -->");
        StringAssert.Contains(content, "<!-- 端点地址 -->");
        StringAssert.Contains(content, "<!-- 超时秒数 -->");

        var actual = store.Load<XmlMappedConfiguration>(
            createIfNotExists: false);
        Assert.AreEqual("主站", actual.Name);
        Assert.IsTrue(actual.Enabled);
        Assert.AreEqual(1, actual.Endpoints.Count);
        Assert.AreEqual(
            "https://example.test",
            actual.Endpoints[0].Address);
        Assert.AreEqual(30, actual.Endpoints[0].TimeoutSeconds);
    }

    [TestMethod(DisplayName = "缺失文件时应遵守 createIfNotExists 参数")]
    public void 缺失文件时应遵守创建参数()
    {
        var store = CreateStore();

        var notCreated = store.Load<TestConfiguration>(
            createIfNotExists: false,
            "missing.xml");

        Assert.IsNotNull(notCreated);
        Assert.IsFalse(File.Exists(Path.Combine(_baseDirectory, "missing.xml")));

        store.Load<TestConfiguration>(
            createIfNotExists: true,
            "created.xml");
        Assert.IsTrue(File.Exists(Path.Combine(_baseDirectory, "created.xml")));
    }

    [TestMethod(DisplayName = "绝对 XML 路径应直接用于存储")]
    public void 绝对路径应直接用于存储()
    {
        var store = CreateStore();
        var absolutePath = Path.Combine(_rootDirectory, "standalone", "settings.xml");
        store.Save(new TestConfiguration { Name = "absolute" }, absolutePath);

        Assert.IsTrue(File.Exists(absolutePath));
        Assert.AreEqual(
            "absolute",
            store.Load<TestConfiguration>(false, absolutePath).Name);
    }

    [TestMethod(DisplayName = "XML 序列化器工厂应支持自定义根节点")]
    public void 序列化器工厂应支持自定义根节点()
    {
        var store = new XmlConfigurationStore(
            new XmlConfigurationStoreOption
            {
                BaseDirectory = _baseDirectory,
                SerializerFactory = type => new XmlSerializer(
                    type,
                    new XmlRootAttribute("custom-settings"))
            });

        store.Save(
            new TestConfiguration { Name = "custom" },
            "custom.xml");

        var document = XDocument.Load(Path.Combine(_baseDirectory, "custom.xml"));
        Assert.AreEqual("custom-settings", document.Root!.Name.LocalName);
        Assert.AreEqual(
            "custom",
            store.Load<TestConfiguration>(false, "custom.xml").Name);
    }

    [TestMethod(DisplayName = "XML 说明注释应支持关闭")]
    public void 说明注释应支持关闭()
    {
        var store = new XmlConfigurationStore(
            new XmlConfigurationStoreOption
            {
                BaseDirectory = _baseDirectory,
                EmitDescriptionComments = false
            });

        store.Save(
            new TestConfiguration { Name = "no-comments" },
            "no-comments.xml");

        var content = File.ReadAllText(Path.Combine(_baseDirectory, "no-comments.xml"));
        Assert.IsFalse(content.Contains("<!--", StringComparison.Ordinal));
    }

    [TestMethod(DisplayName = "自定义 Writer 设置应控制 XML 声明和缩进")]
    public void 自定义Writer设置应控制声明和缩进()
    {
        var configureCallCount = 0;
        var store = new XmlConfigurationStore(
            new XmlConfigurationStoreOption
            {
                BaseDirectory = _baseDirectory,
                OmitXmlDeclaration = true,
                Indent = false,
                ConfigureWriter = _ => configureCallCount++
            });

        store.Save(
            new TestConfiguration { Name = "compact" },
            "compact.xml");

        var content = File.ReadAllText(Path.Combine(_baseDirectory, "compact.xml"));
        Assert.IsFalse(content.StartsWith("<?xml", StringComparison.Ordinal));
        Assert.IsFalse(content.Contains(
            "\n",
            StringComparison.Ordinal));
        Assert.AreEqual(1, configureCallCount);
    }

    [TestMethod(DisplayName = "XML 自定义编码应与声明保持一致")]
    public void 自定义编码应与声明保持一致()
    {
        var encoding = new UnicodeEncoding(
            bigEndian: false,
            byteOrderMark: false);
        var store = new XmlConfigurationStore(
            new XmlConfigurationStoreOption
            {
                BaseDirectory = _baseDirectory,
                Encoding = encoding
            });

        store.Save(
            new TestConfiguration { Name = "UTF-16" },
            "utf16.xml");

        var filePath = Path.Combine(_baseDirectory, "utf16.xml");
        var content = File.ReadAllText(filePath, encoding);
        StringAssert.Contains(content, "encoding=\"utf-16\"");
        Assert.AreEqual(
            "UTF-16",
            store.Load<TestConfiguration>(false, "utf16.xml").Name);
    }

    [TestMethod(DisplayName = "非法 XML 应将解析异常返回给调用方")]
    public void 非法Xml应返回解析异常()
    {
        var store = CreateStore();
        File.WriteAllText(
            Path.Combine(_baseDirectory, "invalid.xml"),
            "<TestConfiguration><Name>未闭合");

        Assert.Throws<InvalidOperationException>(() =>
            store.Load<TestConfiguration>(false, "invalid.xml"));
    }

    [TestMethod(DisplayName = "XML 读取应拒绝 DTD 和外部实体")]
    public void Xml读取应拒绝Dtd和外部实体()
    {
        var store = new XmlConfigurationStore(
            new XmlConfigurationStoreOption
            {
                BaseDirectory = _baseDirectory,
                ConfigureReader = settings =>
                    settings.DtdProcessing = DtdProcessing.Parse
            });
        File.WriteAllText(
            Path.Combine(_baseDirectory, "unsafe.xml"),
            """
            <?xml version="1.0"?>
            <!DOCTYPE TestConfiguration [
              <!ENTITY external SYSTEM "file:///C:/Windows/win.ini">
            ]>
            <TestConfiguration>
              <Name>&external;</Name>
            </TestConfiguration>
            """);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            store.Load<TestConfiguration>(false, "unsafe.xml"));
        Assert.IsInstanceOfType<XmlException>(exception.InnerException);
    }

    [TestMethod(DisplayName = "异步写入失败时应保留原配置并清理临时文件")]
    public async Task 异步写入失败时应保留原配置并清理临时文件()
    {
        var store = CreateStore();
        var relativePath = "atomic.xml";
        store.Save(
            new ThrowingXmlConfiguration { Value = "before" },
            relativePath);
        var filePath = Path.Combine(_baseDirectory, relativePath);
        var originalContent = File.ReadAllBytes(filePath);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.SaveAsync(
                new ThrowingXmlConfiguration
                {
                    ThrowOnRead = true,
                    Value = "after"
                },
                relativePath));

        CollectionAssert.AreEqual(originalContent, File.ReadAllBytes(filePath));
        Assert.AreEqual(
            0,
            Directory.EnumerateFiles(_baseDirectory, "*.tmp", SearchOption.AllDirectories).Count());
    }

    private XmlConfigurationStore CreateStore()
    {
        return new XmlConfigurationStore(
            new XmlConfigurationStoreOption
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
