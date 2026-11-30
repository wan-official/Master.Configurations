using Master.Configuration.Abstractions;
using System.Xml.Serialization;
using YamlDotNet.Serialization;

namespace Master.Configuration.Tests;

[MasterConfigurationDescription("测试配置")]
public sealed class TestConfiguration
{
    [MasterConfigurationDescription("配置名称")]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.Description("配置数量")]
    public int Count { get; set; }

    public double Ratio { get; set; }

    public bool Enabled { get; set; }

    public TestEnvironment Environment { get; set; }

    public List<string> Tags { get; set; } = [];

    public TestEndpoint Endpoint { get; set; } = new();

    public string? Description { get; set; }
}

public sealed class YamlDescriptionOverrideConfiguration
{
    [MasterConfigurationDescription("格式无关说明")]
    [YamlMember(Alias = "yaml-value", Description = "YAML 显式说明")]
    public string ExplicitDescription { get; set; } = string.Empty;

    [MasterConfigurationDescription("保留的格式无关说明")]
    [YamlMember(Alias = "aliased-value")]
    public string AliasOnly { get; set; } = string.Empty;
}

[MasterConfiguration("named/xml-settings.xml")]
[MasterConfigurationDescription("XML 特性配置")]
[XmlRoot("application-settings", Namespace = "urn:master:configuration:test")]
public sealed class XmlMappedConfiguration
{
    [MasterConfigurationDescription("配置名称")]
    [XmlElement("display-name", Namespace = "")]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.Description("是否启用")]
    [XmlAttribute("enabled")]
    public bool Enabled { get; set; }

    [MasterConfigurationDescription("服务端点列表")]
    [XmlArray("endpoints", Namespace = "")]
    [XmlArrayItem("endpoint", typeof(XmlEndpointConfiguration), Namespace = "")]
    public List<XmlEndpointConfiguration> Endpoints { get; set; } = [];

    [XmlIgnore]
    public string Ignored { get; set; } = string.Empty;
}

[MasterConfigurationDescription("XML 服务端点")]
public sealed class XmlEndpointConfiguration
{
    [MasterConfigurationDescription("端点地址")]
    [XmlAttribute("address")]
    public string Address { get; set; } = string.Empty;

    [MasterConfigurationDescription("超时秒数")]
    [XmlElement("timeout-seconds")]
    public int TimeoutSeconds { get; set; }
}

public sealed class ThrowingXmlConfiguration
{
    private string _value = string.Empty;

    [XmlIgnore]
    public bool ThrowOnRead { get; set; }

    public string Value
    {
        get
        {
            if (ThrowOnRead)
            {
                throw new InvalidOperationException("XML 序列化测试异常。");
            }

            return _value;
        }
        set => _value = value;
    }
}

public sealed class TestEndpoint
{
    public string Address { get; set; } = string.Empty;
}

public enum TestEnvironment
{
    Development,
    Production
}

[MasterConfiguration("named/application.yaml")]
public sealed class AttributedTestConfiguration
{
    public string Value { get; set; } = string.Empty;
}

public sealed class ThrowingTestConfiguration
{
    private string _value = string.Empty;

    public bool ThrowOnRead { get; set; }

    public string Value
    {
        get
        {
            if (ThrowOnRead)
            {
                throw new InvalidOperationException("序列化测试异常。");
            }

            return _value;
        }
        set => _value = value;
    }
}
