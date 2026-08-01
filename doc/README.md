# MasterConfigurations

面向 .NET 8 的轻量级配置管理组件，提供统一的配置读取、保存、缓存与变更通知能力。当前内置 JSON 文件存储实现，并支持通过依赖注入按键（Keyed Services）注册多个配置服务实例。

## 项目结构

| 项目                                | 说明                                                         |
| ----------------------------------- | ------------------------------------------------------------ |
| `Master.Configuration.Abstractions` | 配置服务与存储接口，以及配置文件映射特性。                   |
| `Master.Configuration.Core`         | 配置服务实现，包含缓存、并发控制和配置变更通知。             |
| `Master.Configuration.Json`         | 基于 `System.Text.Json` 的 JSON 文件存储实现及 DI 注册扩展。 |
| `Master.Configurations.Test`        | 控制台示例项目。                                             |

## 功能特性

- 支持同步和异步读取、保存配置。
- 默认按配置类型自动推导 JSON 文件名。
- 使用 `MasterConfigurationAttribute` 指定配置文件名称。
- 支持为同一配置类型指定不同配置文件路径。
- 内存缓存配置对象，减少重复文件读取。
- 支持通过 `OnChange` 订阅由配置服务保存操作触发的变更通知。
- JSON 保存采用临时文件再替换的方式，降低写入中断导致文件损坏的风险。
- 支持通过 Keyed Services 注册多个独立的配置服务实例。

## 环境要求

- .NET 8 SDK
- Visual Studio 2026 或更高版本（可选）

## 构建

在解决方案根目录执行：

```
dotnet build Master.Configurations.slnx
```

## 快速开始

### 1. 引用 JSON 配置项目

在应用项目中引用 `Master.Configuration.Json`：

```
YourApplication.csproj
<ItemGroup>
  <ProjectReference Include="..\MasterConfigurations\src\Master.Configuration.Json\Master.Configuration.Json.csproj" />
</ItemGroup>
```

并确保项目引用了依赖注入实现包：

```
YourApplication.csproj
<ItemGroup>
  <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="10.0.10" />
</ItemGroup>
```

### 2. 定义配置模型

使用 `MasterConfigurationAttribute` 指定默认配置文件名：

```
UserOptions.cs
using Master.Configuration.Abstractions;

[MasterConfiguration("user-options.json")]
public class UserOptions
{
    public string UserName { get; set; } = "Administrator";

    public string Theme { get; set; } = "Light";

    public int RefreshIntervalSeconds { get; set; } = 30;
}
```

如果未标记该特性，默认文件名为 `<类型名>.json`，例如 `UserOptions.json`。

### 3. 注册配置服务

```
Program.cs
using Master.Configuration.Abstractions;
using Master.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

services.AddMasterJsonConfigurationServices(
    new JsonConfigurationStoreOption
    {
        BaseDirectory = "configs"
    },
    key: "json");

using var serviceProvider = services.BuildServiceProvider();

var configurationService = serviceProvider
    .GetRequiredKeyedService<IConfigurationService>("json");
```

### 4. 读取与保存配置

```
Program.cs
var options = configurationService.Get<UserOptions>();

Console.WriteLine(options.UserName);

var saved = configurationService.Save<UserOptions>(options =>
{
    options.UserName = "wan";
    options.Theme = "Dark";
});

Console.WriteLine($"保存结果：{saved}");
```

首次调用 `Get<T>()` 时，如果默认配置文件不存在，将创建默认实例并写入文件。

## 配置文件位置

### 默认文件

未传入文件路径时，JSON 配置文件固定保存至：

```
<AppContext.BaseDirectory>/configs/<配置文件名>

```

例如：

```
bin/Debug/net8.0/configs/user-options.json

```

### 指定文件路径

可为同一个配置类型指定不同的配置文件：

```
Program.cs
var deviceA = configurationService.Get<UserOptions>("devices/device-a.json");

configurationService.Save<UserOptions>("devices/device-b.json", options =>
{
    options.UserName = "Device B";
});
```

相对路径会基于 `JsonConfigurationStoreOption.BaseDirectory` 解析；绝对路径会直接使用。

```
Program.cs
var absolutePath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "MyApplication",
    "user-options.json");

var options = configurationService.Get<UserOptions>(absolutePath);
```

## 异步 API

读取和保存均提供异步版本：

```
Program.cs
var options = await configurationService.GetAsync<UserOptions>();

var saved = await configurationService.SaveAsync<UserOptions>(options =>
{
    options.RefreshIntervalSeconds = 60;
});
```

也可以传入指定路径：

```
Program.cs
var options = await configurationService.GetAsync<UserOptions>("devices/device-a.json");

await configurationService.SaveAsync<UserOptions>(
    "devices/device-a.json",
    options => options.Theme = "Dark");
```

## 监听配置变更

`OnChange<T>` 用于订阅通过当前 `IConfigurationService` 实例执行保存操作所产生的变更通知。

```
Program.cs
using var subscription = configurationService.OnChange<UserOptions>(options =>
{
    Console.WriteLine(
        $"配置已更新：UserName={options.UserName}，Theme={options.Theme}");
});

configurationService.Save<UserOptions>(options =>
{
    options.Theme = "Dark";
});
```

释放订阅对象后将停止监听：

```
Program.cs
subscription.Dispose();
```

> `OnChange<T>` 当前用于通知由 `Save` 或 `SaveAsync` 发起的应用内配置更新，不包含外部修改 JSON 文件的文件系统监听。

## JSON 序列化选项

`JsonConfigurationStoreOption` 可用于自定义配置目录与 `System.Text.Json` 序列化行为：

```
Program.cs
using System.Text.Json;
using System.Text.Json.Serialization;
using Master.Configuration.Json;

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

services.AddMasterJsonConfigurationServices(options, key: "json");
```

默认序列化选项包含：

- 格式化输出 JSON；
- 允许 JSON 尾随逗号；
- 序列化字段；
- 保留默认值；
- 支持完整 Unicode 字符集；
- 支持命名浮点数文本。

## 多配置服务实例

可使用不同的键注册多个配置服务：

```
Program.cs
services.AddMasterJsonConfigurationServices(
    new JsonConfigurationStoreOption { BaseDirectory = "configs/local" },
    key: "local");

services.AddMasterJsonConfigurationServices(
    new JsonConfigurationStoreOption { BaseDirectory = "configs/production" },
    key: "production");

using var serviceProvider = services.BuildServiceProvider();

var localConfiguration = serviceProvider
    .GetRequiredKeyedService<IConfigurationService>("local");

var productionConfiguration = serviceProvider
    .GetRequiredKeyedService<IConfigurationService>("production");
```

## 核心接口

`IConfigurationService` 提供以下主要成员：

| 方法                         | 说明                       |
| ---------------------------- | -------------------------- |
| `Get<T>()`                   | 读取默认配置文件。         |
| `Get<T>(string filePath)`    | 从指定文件读取配置。       |
| `GetAsync<T>()`              | 异步读取默认配置文件。     |
| `Save<T>(Action<T>)`         | 修改并保存默认配置。       |
| `Save<T>(string, Action<T>)` | 修改并保存到指定文件。     |
| `SaveAsync<T>(...)`          | 异步保存配置。             |
| `OnChange<T>(Action<T>)`     | 订阅配置保存后的变更通知。 |

## 示例

可运行示例项目验证基本功能：

```
dotnet run --project samples/Master.Configurations.Test/Master.Configurations.Test.csproj
```

## 许可证

本项目采用仓库中 `LICENSE.txt` 所述的许可证。