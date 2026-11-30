using System.Collections.Concurrent;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Master.Configuration.Core;
using Master.Configuration.Xml.Serialization;

namespace Master.Configuration.Xml;

/// <summary>
/// 使用 <see cref="XmlSerializer"/> 对配置对象进行 XML 文件持久化。
/// </summary>
public sealed class XmlConfigurationStore : FileConfigurationStore
{
    private readonly XmlConfigurationStoreOption _options;
    private readonly ConcurrentDictionary<Type, XmlSerializer> _serializers = new();

    /// <summary>
    /// 初始化 XML 配置存储。
    /// </summary>
    /// <param name="options">存储与序列化选项；为空时使用默认选项。</param>
    public XmlConfigurationStore(XmlConfigurationStoreOption? options)
        : base(
            options?.BaseDirectory ?? XmlConfigurationStoreOption.DefaultBaseDirectory,
            ".xml")
    {
        _options = options ?? new XmlConfigurationStoreOption();
        ArgumentNullException.ThrowIfNull(_options.Encoding);
        ArgumentNullException.ThrowIfNull(_options.SerializerFactory);
        ArgumentNullException.ThrowIfNull(_options.Namespaces);
    }

    /// <inheritdoc />
    protected override T? Deserialize<T>(Stream stream) where T : class
    {
        using var reader = XmlReader.Create(stream, CreateReaderSettings());
        return GetSerializer(typeof(T)).Deserialize(reader) as T;
    }

    /// <inheritdoc />
    protected override async Task<T?> DeserializeAsync<T>(Stream stream) where T : class
    {
        await using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer).ConfigureAwait(false);
        buffer.Position = 0;
        return Deserialize<T>(buffer);
    }

    /// <inheritdoc />
    protected override void Serialize<T>(Stream stream, T option) where T : class
    {
        using var buffer = SerializeToBuffer(option);
        buffer.CopyTo(stream);
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync<T>(Stream stream, T option) where T : class
    {
        await using var buffer = SerializeToBuffer(option);
        await buffer.CopyToAsync(stream).ConfigureAwait(false);
    }

    private MemoryStream SerializeToBuffer<T>(T option) where T : class
    {
        using var serializationBuffer = new MemoryStream();
        using (var serializationWriter = XmlWriter.Create(
                   serializationBuffer,
                   CreateIntermediateWriterSettings()))
        {
            GetSerializer(typeof(T)).Serialize(
                serializationWriter,
                option,
                _options.Namespaces);
        }

        serializationBuffer.Position = 0;
        var document = XDocument.Load(
            serializationBuffer,
            LoadOptions.None);
        if (_options.EmitDescriptionComments)
        {
            new XmlDescriptionCommentEmitter().AddComments(document, typeof(T));
        }

        var outputBuffer = new MemoryStream();
        try
        {
            var outputSettings = CreateWriterSettings();
            if (document.Declaration is not null)
            {
                document.Declaration.Encoding = outputSettings.Encoding.WebName;
            }

            using (var outputWriter = XmlWriter.Create(outputBuffer, outputSettings))
            {
                document.Save(outputWriter);
            }

            outputBuffer.Position = 0;
            return outputBuffer;
        }
        catch
        {
            outputBuffer.Dispose();
            throw;
        }
    }

    private XmlSerializer GetSerializer(Type type)
    {
        return _serializers.GetOrAdd(type, configuredType =>
        {
            var serializer = _options.SerializerFactory(configuredType);
            return serializer
                ?? throw new InvalidOperationException(
                    $"无法为类型 {configuredType.FullName} 创建 XmlSerializer。");
        });
    }

    private XmlReaderSettings CreateReaderSettings()
    {
        var settings = new XmlReaderSettings
        {
            Async = false,
            CheckCharacters = true,
            CloseInput = false,
            DtdProcessing = DtdProcessing.Prohibit,
            IgnoreComments = true,
            IgnoreWhitespace = false,
            XmlResolver = null
        };

        _options.ConfigureReader?.Invoke(settings);

        settings.Async = false;
        settings.CloseInput = false;
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        return settings;
    }

    private XmlWriterSettings CreateIntermediateWriterSettings()
    {
        return new XmlWriterSettings
        {
            Async = false,
            CheckCharacters = true,
            CloseOutput = false,
            Encoding = _options.Encoding,
            Indent = false,
            OmitXmlDeclaration = false
        };
    }

    private XmlWriterSettings CreateWriterSettings()
    {
        var settings = new XmlWriterSettings
        {
            Async = false,
            CheckCharacters = true,
            CloseOutput = false,
            Encoding = _options.Encoding,
            Indent = _options.Indent,
            NewLineHandling = NewLineHandling.Replace,
            OmitXmlDeclaration = _options.OmitXmlDeclaration
        };

        _options.ConfigureWriter?.Invoke(settings);

        settings.Async = false;
        settings.CloseOutput = false;
        return settings;
    }
}
