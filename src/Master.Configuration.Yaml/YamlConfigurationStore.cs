using System.ComponentModel;
using System.Reflection;
using System.Text;
using Master.Configuration.Abstractions;
using Master.Configuration.Core;
using YamlDotNet.Serialization;

namespace Master.Configuration.Yaml;

/// <summary>
/// 使用 YamlDotNet 对配置对象进行 YAML 文件持久化。
/// </summary>
public sealed class YamlConfigurationStore : FileConfigurationStore
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly ISerializer _serializer;
    private readonly IDeserializer _deserializer;

    /// <summary>
    /// 初始化 YAML 配置存储。
    /// </summary>
    /// <param name="options">存储与序列化选项；为空时使用默认选项。</param>
    public YamlConfigurationStore(YamlConfigurationStoreOption? options)
        : base(
            options is null
                ? new YamlConfigurationStoreOption().BaseDirectory
                : options.BaseDirectory,
            ".yaml")
    {
        var resolvedOptions = options ?? new YamlConfigurationStoreOption();
        ArgumentNullException.ThrowIfNull(resolvedOptions.Serializer);
        ArgumentNullException.ThrowIfNull(resolvedOptions.Deserializer);

        _serializer = resolvedOptions.Serializer;
        _deserializer = resolvedOptions.Deserializer;
    }

    /// <inheritdoc />
    protected override T? Deserialize<T>(Stream stream) where T : class
    {
        using var reader = new StreamReader(
            stream,
            Utf8NoBom,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 4096,
            leaveOpen: true);

        return _deserializer.Deserialize<T>(reader);
    }

    /// <inheritdoc />
    protected override async Task<T?> DeserializeAsync<T>(Stream stream) where T : class
    {
        using var reader = new StreamReader(
            stream,
            Utf8NoBom,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 4096,
            leaveOpen: true);

        var content = await reader.ReadToEndAsync().ConfigureAwait(false);
        return _deserializer.Deserialize<T>(content);
    }

    /// <inheritdoc />
    protected override void Serialize<T>(Stream stream, T option) where T : class
    {
        using var writer = new StreamWriter(
            stream,
            Utf8NoBom,
            bufferSize: 4096,
            leaveOpen: true);

        writer.Write(Serialize(option));
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync<T>(Stream stream, T option) where T : class
    {
        await using var writer = new StreamWriter(
            stream,
            Utf8NoBom,
            bufferSize: 4096,
            leaveOpen: true);

        await writer.WriteAsync(Serialize(option)).ConfigureAwait(false);
    }

    private string Serialize<T>(T option) where T : class
    {
        var yaml = _serializer.Serialize(option);
        var description = GetDescription(option.GetType());
        if (description is null)
        {
            return yaml;
        }

        var builder = new StringBuilder(description.Length + yaml.Length + 16);
        foreach (var line in description.ReplaceLineEndings("\n").Split('\n'))
        {
            builder.Append('#');
            if (line.Length > 0)
            {
                builder.Append(' ').Append(line);
            }

            builder.AppendLine();
        }

        return builder.Append(yaml).ToString();
    }

    private static string? GetDescription(Type type)
    {
        var configurationDescription = type
            .GetCustomAttribute<MasterConfigurationDescriptionAttribute>(inherit: true)
            ?.Description;
        if (!string.IsNullOrWhiteSpace(configurationDescription))
        {
            return configurationDescription;
        }

        var description = type
            .GetCustomAttribute<DescriptionAttribute>(inherit: true)
            ?.Description;
        return string.IsNullOrWhiteSpace(description) ? null : description;
    }
}
