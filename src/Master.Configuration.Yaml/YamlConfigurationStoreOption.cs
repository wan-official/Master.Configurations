using YamlDotNet.Serialization;

namespace Master.Configuration.Yaml;

/// <summary>
/// 配置基于 YAML 文件的配置存储行为。
/// </summary>
public sealed class YamlConfigurationStoreOption
{
    /// <summary>
    /// 获取配置文件的基础目录。相对路径以应用程序基目录为起点。
    /// </summary>
    public string BaseDirectory { get; init; } = "configs";

    /// <summary>
    /// 获取用于生成 YAML 内容的序列化器。
    /// </summary>
    /// <remarks>
    /// 使用 <see cref="CreateSerializerBuilder"/> 创建自定义序列化器时，
    /// 会自动启用配置说明到 YAML 注释的转换。
    /// </remarks>
    public ISerializer Serializer { get; init; } = CreateSerializerBuilder().Build();

    /// <summary>
    /// 获取用于读取 YAML 内容的反序列化器。
    /// </summary>
    public IDeserializer Deserializer { get; init; } = new DeserializerBuilder()
        .IgnoreUnmatchedProperties()
        .Build();

    /// <summary>
    /// 创建启用格式无关配置说明的 YamlDotNet 序列化器构建器。
    /// </summary>
    /// <returns>已配置基础输出样式和说明转换的序列化器构建器。</returns>
    public static SerializerBuilder CreateSerializerBuilder()
    {
        return new SerializerBuilder()
            .WithIndentedSequences()
            .WithMasterConfigurationDescriptions();
    }
}
