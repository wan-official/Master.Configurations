# MasterConfigurations

面向 .NET 8 的轻量级配置管理组件，提供统一的配置读取、保存、缓存与变更通知能力。当前内置 JSON、XML 和 YAML 文件存储实现，并支持通过依赖注入 Keyed Services 注册多个独立配置服务。

## 项目结构

| 项目 | 说明 |
| --- | --- |
| `Master.Configuration.Abstractions` | 配置服务与存储接口，以及配置文件映射特性 |
| `Master.Configuration.Core` | 配置服务、缓存、变更通知和文件存储公共行为 |
| `Master.Configuration.Json` | 基于 `System.Text.Json` 的 JSON 文件存储与 DI 扩展 |
| `Master.Configuration.Xml` | 基于 `XmlSerializer` 的 XML 文件存储与 DI 扩展 |
| `Master.Configuration.Yaml` | 基于 `YamlDotNet` 的 YAML 文件存储与 DI 扩展 |
| `Master.Configuration.Tests` | JSON、XML、YAML、路径解析和 DI 集成测试 |
| `Master.Configurations.Test` | 控制台示例项目 |

## 功能特性

- 支持同步和异步读取、保存配置。
- 支持 JSON、XML、YAML 和显式 `.yml` 文件路径。
- 默认按配置类型推导 `.json`、`.xml` 或 `.yaml` 文件名。
- 使用 `MasterConfigurationAttribute` 指定默认文件名。
- 支持绝对路径及基于 `BaseDirectory` 解析的相对路径。
- 保存时使用同目录唯一临时文件并替换目标文件，失败时清理临时文件。
- 内存缓存配置对象，减少重复文件读取。
- 通过 `OnChange` 订阅当前配置服务执行的保存变更。
- 支持 Keyed Services 注册多个格式或目录的配置服务。

## 环境要求

- .NET 8 SDK
- 可选：Visual Studio 2026 或更高版本

## 构建与测试

```powershell
dotnet build Master.Configurations.slnx
dotnet test Master.Configurations.slnx
```

## 快速开始

### 1. 引用配置格式项目

JSON：

```xml
<ItemGroup>
  <ProjectReference Include="..\MasterConfigurations\src\Master.Configuration.Json\Master.Configuration.Json.csproj" />
</ItemGroup>
```

YAML：

```xml
<ItemGroup>
  <ProjectReference Include="..\MasterConfigurations\src\Master.Configuration.Yaml\Master.Configuration.Yaml.csproj" />
</ItemGroup>
```

XML：

```xml
<ItemGroup>
  <ProjectReference Include="..\MasterConfigurations\src\Master.Configuration.Xml\Master.Configuration.Xml.csproj" />
</ItemGroup>
```

XML 实现使用 .NET 内置类型，不需要额外的第三方序列化包。

应用程序还需要提供 `Microsoft.Extensions.DependencyInjection` 实现。

### 2. 定义配置模型

```csharp
public sealed class UserOptions
{
    public string UserName { get; set; } = "Administrator";

    public string Theme { get; set; } = "Light";

    public int RefreshIntervalSeconds { get; set; } = 30;
}
```

未使用 `MasterConfigurationAttribute` 时，默认文件名分别为 `UserOptions.json`、`UserOptions.xml` 和 `UserOptions.yaml`。

可通过特性固定文件名：

```csharp
using Master.Configuration.Abstractions;

[MasterConfiguration("user-options.yaml")]
public sealed class UserOptions
{
}
```

特性名称优先于格式默认文件名并被原样使用。若同一个模型要同时使用多种格式，建议不指定带格式扩展名的特性，或在调用时传入各自的显式路径。

### 格式无关的配置说明

配置模型只需依赖 `Master.Configuration.Abstractions`，使用格式无关的 `MasterConfigurationDescriptionAttribute` 描述类型和成员：

```csharp
using Master.Configuration.Abstractions;

[MasterConfigurationDescription("应用服务配置")]
public sealed class ServerOptions
{
    [MasterConfigurationDescription("服务监听地址")]
    public string Host { get; set; } = "127.0.0.1";

    [MasterConfigurationDescription("服务监听端口，范围 1-65535")]
    public int Port { get; set; } = 8080;
}
```

YAML Store 将类型说明输出为文件头注释，将成员说明输出到对应键之前：

```yaml
# 应用服务配置
# 服务监听地址
Host: 127.0.0.1
# 服务监听端口，范围 1-65535
Port: 8080
```

XML Store 将同一说明输出为 XML 注释：

```xml
<?xml version="1.0" encoding="utf-8"?>
<!-- 应用服务配置 -->
<ServerOptions>
  <!-- 服务监听地址 -->
  <Host>127.0.0.1</Host>
  <!-- 服务监听端口，范围 1-65535 -->
  <Port>8080</Port>
</ServerOptions>
```

该特性继承自 .NET 的 `DescriptionAttribute`，XML/YAML 实现也支持直接使用标准 `[Description]`。JSON 不支持注释会忽略注释信息，因此同一模型无需引用任何具体序列化库；其他实现可将同一说明用于注释、Schema 或文档生成。

如果同时设置了 YamlDotNet 的 `YamlMemberAttribute.Description`，该显式说明优先；但配置模型因此只适合 YAML 实现。只有通用说明的模型不会引用任何具体序列化库。

### 3. 注册 JSON、XML 或 YAML 配置服务

```csharp
using Master.Configuration.Abstractions;
using Master.Configuration.Json;
using Master.Configuration.Xml;
using Master.Configuration.Yaml;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

services.AddMasterJsonConfigurationServices(
    key: "json",
    options: new JsonConfigurationStoreOption
    {
        BaseDirectory = "configs/json"
    });

services.AddMasterYamlConfigurationServices(
    key: "yaml",
    options: new YamlConfigurationStoreOption
    {
        BaseDirectory = "configs/yaml"
    });

services.AddMasterXmlConfigurationServices(
    key: "xml",
    options: new XmlConfigurationStoreOption
    {
        BaseDirectory = "configs/xml"
    });

using var serviceProvider = services.BuildServiceProvider();

var jsonConfiguration = serviceProvider
    .GetRequiredKeyedService<IConfigurationService>("json");
var yamlConfiguration = serviceProvider
    .GetRequiredKeyedService<IConfigurationService>("yaml");
var xmlConfiguration = serviceProvider
    .GetRequiredKeyedService<IConfigurationService>("xml");
```

键默认为 `json`、`xml` 或 `yaml`，也可以通过不同键注册多组目录或序列化选项。

### 4. 读取与保存配置

```csharp
var options = yamlConfiguration.Get<UserOptions>();

Console.WriteLine(options.UserName);

var saved = yamlConfiguration.Save<UserOptions>(option =>
{
    option.UserName = "wan";
    option.Theme = "Dark";
});

Console.WriteLine($"保存结果：{saved}");
```

首次读取时，默认会创建并保存新配置实例。需要缺失文件不落盘时，可直接通过 Store 调用：

```csharp
var store = serviceProvider.GetRequiredKeyedService<IConfigurationStore>("yaml");
var options = store.Load<UserOptions>(createIfNotExists: false);
```

## 配置文件路径

### 默认文件

`BaseDirectory` 是相对路径时，以 `<AppContext.BaseDirectory>` 为起点；为空时直接使用应用程序基目录。默认选项的 `BaseDirectory` 为 `configs`。

```text
<AppContext.BaseDirectory>/configs/UserOptions.xml
```

### 指定相对路径

相对路径始终基于当前 Store 的 `BaseDirectory`：

```csharp
var deviceA = yamlConfiguration.Get<UserOptions>(
    Path.Join("devices", "device-a.yml"));

yamlConfiguration.Save<UserOptions>(
    Path.Join("devices", "device-b.yml"),
    options => options.UserName = "Device B");
```

### 指定绝对路径

绝对路径直接使用：

```csharp
var absolutePath = Path.Join(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "MyApplication",
    "user-options.yaml");

var options = yamlConfiguration.Get<UserOptions>(absolutePath);
```

## 异步 API

```csharp
var options = await yamlConfiguration.GetAsync<UserOptions>();

var saved = await yamlConfiguration.SaveAsync<UserOptions>(
    Path.Join("devices", "device-a.yml"),
    option => option.RefreshIntervalSeconds = 60);
```

YAML/XmlSerializer 的序列化和反序列化本身是同步执行；异步 API 使用异步文件流读写。

## 监听配置变更

`OnChange<T>` 用于订阅通过当前 `IConfigurationService` 实例执行的保存操作：

```csharp
using var subscription = yamlConfiguration.OnChange<UserOptions>(options =>
{
    Console.WriteLine(
        $"配置已更新：UserName={options.UserName}，Theme={options.Theme}");
});

yamlConfiguration.Save<UserOptions>(options =>
{
    options.Theme = "Dark";
});
```

该通知不包含外部修改配置文件产生的文件系统事件。

## JSON 序列化选项

```csharp
var options = new JsonConfigurationStoreOption
{
    BaseDirectory = "application-data",
    JsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    }
};

services.AddMasterJsonConfigurationServices(
    key: "json",
    options: options);
```

默认 JSON 选项包含格式化输出、尾随逗号支持、字段序列化、完整 Unicode 输出和命名浮点数字面量支持。

## YAML 序列化选项

默认 YAML 使用 UTF-8 无 BOM 输出，缩进序列中的元素，并忽略配置模型中不存在的 YAML 属性。

可以分别替换 YamlDotNet 的序列化器和反序列化器：

```csharp
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

var options = new YamlConfigurationStoreOption
{
    BaseDirectory = "application-data",
    Serializer = YamlConfigurationStoreOption.CreateSerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build(),
    Deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build()
};

services.AddMasterYamlConfigurationServices(
    key: "yaml",
    options: options);
```

序列化器和反序列化器应使用兼容的命名规则。显式文件路径也支持 `.yml` 扩展名。

`CreateSerializerBuilder()` 已启用缩进序列和格式无关配置说明映射。如果从原始 `SerializerBuilder` 构建自定义序列化器，请追加 `.WithMasterConfigurationDescriptions()`，否则成员说明不会转换为 YAML 注释。

## XML 序列化选项

XML 默认使用 UTF-8 无 BOM，输出 XML 声明并启用缩进。读取器始终禁用 DTD，并将 `XmlResolver` 设为空，以防止外部实体解析。

```csharp
using System.Text;
using System.Xml;
using Master.Configuration.Xml;

var options = new XmlConfigurationStoreOption
{
    BaseDirectory = "application-data",
    Indent = true,
    EmitDescriptionComments = true,
    OmitXmlDeclaration = false,
    Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
    ConfigureReader = settings =>
    {
        settings.MaxCharactersInDocument = 1_000_000;
    },
    ConfigureWriter = settings =>
    {
        settings.NewLineChars = "\n";
    }
};

services.AddMasterXmlConfigurationServices(
    key: "xml",
    options: options);
```

XML 字段和元素名称遵循标准的 `XmlRootAttribute`、`XmlElementAttribute`、`XmlAttributeAttribute`、`XmlArrayAttribute` 和 `XmlIgnoreAttribute`。默认会抑制自动生成的 `xsi`/`xsd` 命名空间；需要自定义根节点、映射覆盖或命名空间时，可配置 `SerializerFactory` 和 `Namespaces`。

说明注释基于保存时的模型元数据重新生成。XML Attribute/Text 成员没有可插入的独立子元素，因此其注释会放在所属元素之前。

保存操作不会保留与模型无关的手工 XML 注释。使用完全自定义的 `XmlAttributeOverrides` 时，通用说明仍按模型上的标准 XML 映射 Attribute 定位；需要非标准映射时建议关闭 `EmitDescriptionComments`，避免注释附着位置与自定义映射不一致。

## 多配置服务实例

```csharp
services.AddMasterYamlConfigurationServices(
    key: "local",
    options: new YamlConfigurationStoreOption
    {
        BaseDirectory = "configs/local"
    });

services.AddMasterYamlConfigurationServices(
    key: "production",
    options: new YamlConfigurationStoreOption
    {
        BaseDirectory = "configs/production"
    });
```

## 核心接口

| 方法 | 说明 |
| --- | --- |
| `Get<T>()` | 读取默认配置文件 |
| `Get<T>(string filePath)` | 读取指定配置文件 |
| `GetAsync<T>()` | 异步读取默认配置文件 |
| `Save<T>(Action<T>)` | 修改并保存默认配置 |
| `Save<T>(string, Action<T>)` | 修改并保存指定文件 |
| `SaveAsync<T>(...)` | 异步修改并保存配置 |
| `OnChange<T>(Action<T>)` | 订阅保存后的配置变更 |

## 示例

```powershell
dotnet run --project samples/Master.Configurations.Test/Master.Configurations.Test.csproj
```

示例会分别向 JSON、XML 和 YAML 配置目录写入 `TestOption`。

## 许可证

本项目采用仓库中 `LICENSE.txt` 所述许可证。
