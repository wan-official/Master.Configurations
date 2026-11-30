using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace Master.Configuration.Xml;

/// <summary>
/// 配置基于 XML 文件的配置存储行为。
/// </summary>
public sealed class XmlConfigurationStoreOption
{
    internal const string DefaultBaseDirectory = "configs";

    /// <summary>
    /// 获取配置文件的基础目录。相对路径以应用程序基目录为起点。
    /// </summary>
    public string BaseDirectory { get; init; } = DefaultBaseDirectory;

    /// <summary>
    /// 获取 XML 输出使用的编码，默认为 UTF-8 且不写入 BOM。
    /// </summary>
    public Encoding Encoding { get; init; } = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// 获取一个值，指示是否对 XML 输出进行缩进。
    /// </summary>
    public bool Indent { get; init; } = true;

    /// <summary>
    /// 获取一个值，指示是否省略 XML 声明。
    /// </summary>
    public bool OmitXmlDeclaration { get; init; }

    /// <summary>
    /// 获取一个值，指示是否将配置说明输出为 XML 注释。
    /// </summary>
    public bool EmitDescriptionComments { get; init; } = true;

    /// <summary>
    /// 获取 XML 序列化器工厂。
    /// </summary>
    /// <remarks>
    /// 工厂创建的序列化器结果会按配置类型缓存。
    /// </remarks>
    public Func<Type, XmlSerializer> SerializerFactory { get; init; } =
        static type => new XmlSerializer(type);

    /// <summary>
    /// 获取序列化时使用的 XML 命名空间。
    /// 默认抑制自动生成的 <c>xsi</c> 与 <c>xsd</c> 命名空间。
    /// </summary>
    public XmlSerializerNamespaces Namespaces { get; init; } =
        CreateEmptyNamespaces();

    /// <summary>
    /// 获取用于调整读取设置的回调。
    /// </summary>
    /// <remarks>
    /// 回调执行后，DTD 处理仍会被强制禁用，外部 XML 解析器仍保持为空。
    /// </remarks>
    public Action<XmlReaderSettings>? ConfigureReader { get; init; }

    /// <summary>
    /// 获取用于调整写入设置的回调。
    /// </summary>
    public Action<XmlWriterSettings>? ConfigureWriter { get; init; }

    private static XmlSerializerNamespaces CreateEmptyNamespaces()
    {
        var namespaces = new XmlSerializerNamespaces();
        namespaces.Add(string.Empty, string.Empty);
        return namespaces;
    }
}
