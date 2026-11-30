using Master.Configuration.Abstractions;

namespace Master.Configurations.Test.Models;

[MasterConfigurationDescription("示例应用配置")]
public sealed class TestOption
{
    [MasterConfigurationDescription("配置名称")]
    public string Name { get; set; } = string.Empty;

    [MasterConfigurationDescription("配置值")]
    public string Value { get; set; } = string.Empty;
}
