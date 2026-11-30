using System.ComponentModel;

namespace Master.Configuration.Abstractions;

/// <summary>
/// 为配置类型或成员提供与存储格式无关的说明。
/// </summary>
/// <remarks>
/// 具体存储实现可将该说明映射为文件注释、架构说明或编辑器提示；
/// 不支持注释的格式可以忽略该信息，不影响配置序列化。
/// </remarks>
[AttributeUsage(
    AttributeTargets.Class
    | AttributeTargets.Struct
    | AttributeTargets.Property
    | AttributeTargets.Field,
    AllowMultiple = false,
    Inherited = true)]
public sealed class MasterConfigurationDescriptionAttribute : DescriptionAttribute
{
    /// <summary>
    /// 初始化配置说明。
    /// </summary>
    /// <param name="description">配置类型或成员的说明。</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="description"/> 为空或仅包含空白字符。
    /// </exception>
    public MasterConfigurationDescriptionAttribute(string description)
        : base(description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
    }
}
