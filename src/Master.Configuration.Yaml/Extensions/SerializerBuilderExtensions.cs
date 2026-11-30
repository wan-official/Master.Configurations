using Master.Configuration.Yaml.Serialization;
using YamlDotNet.Serialization;

namespace Master.Configuration.Yaml;

/// <summary>
/// 为 YamlDotNet 序列化器提供 Master.Configurations 元数据适配。
/// </summary>
public static class SerializerBuilderExtensions
{
    /// <summary>
    /// 使序列化器将配置成员的格式无关说明输出为 YAML 注释。
    /// </summary>
    /// <param name="builder">YamlDotNet 序列化器构建器。</param>
    /// <returns>传入的序列化器构建器。</returns>
    public static SerializerBuilder WithMasterConfigurationDescriptions(
        this SerializerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithTypeInspector(
            inner => inner is MasterConfigurationDescriptionTypeInspector
                ? inner
                : new MasterConfigurationDescriptionTypeInspector(inner));
    }
}
