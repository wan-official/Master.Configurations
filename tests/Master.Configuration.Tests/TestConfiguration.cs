using Master.Configuration.Abstractions;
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
