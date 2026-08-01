namespace Master.Configuration.Abstractions;

/// <summary>
/// 标记某个类为一个配置节(Configuration Section),用于指定该配置类对应的存储标识（文件名/表名/键名等）
/// 该特性仅可应用于类(Class),通过 <see cref="AttributeUsageAttribute"/> 进行限制。
/// </summary>
/// <remarks>
/// 使用场景:通常配合配置加载/序列化机制使用,框架在加载配置时,
/// 可通过反射读取该特性的 <see cref="Name"/> 属性,确定该配置类应从哪个文件中读取或写入配置数据。
/// </remarks>
[AttributeUsage(AttributeTargets.Class)]
public class MasterConfigurationAttribute : Attribute
{
    /// <summary>
    /// 配置节对应的存储标识：
    /// - JSON 实现下通常是文件名（如 "app.json"）
    /// - 数据库实现下可作为表名或Key
    /// - XML 实现下可作为文件名
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 可选的附加信息,用于存储与该配置节相关的额外数据或元信息。
    /// </summary>
    public object? Tag { get; set; }

    /// <summary>
    /// 初始化 <see cref="MasterConfigurationAttribute"/> 类的新实例。
    /// </summary>
    /// <param name="name">
    /// 配置文件的名称(可包含扩展名,如 "app.json"),用于标识该配置类对应的存储文件。
    /// </param>
    public MasterConfigurationAttribute(string name)
    {
       this.Name = name;
    }

  
}
