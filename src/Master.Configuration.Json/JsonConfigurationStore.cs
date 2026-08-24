using System.Reflection;
using System.Text.Json;
using Master.Configuration.Abstractions;

namespace Master.Configuration.Json;

public sealed class JsonConfigurationStore : IConfigurationStore
{
    private readonly JsonConfigurationStoreOption _options;

    public JsonConfigurationStore(JsonConfigurationStoreOption? options)
    {
        _options = options ?? new JsonConfigurationStoreOption();
    }

    

    public ValueTask DeleteAsync<T>(string? filePath = null) where T : class
    {
        var file = GetFileName<T>(filePath);
        File.Delete(file);
        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> ExistsAsync<T>(string? filePath = null) where T : class
    {
        var file = GetFileName<T>(filePath);
        return new ValueTask<bool>(File.Exists(file));
    }

    public async Task<T> LoadAsync<T>(bool createIfNotExists = true, string? filePath = null) where T : class, new()
    {
        var file = GetFileName<T>(filePath);
        if (!File.Exists(file))
        {
            var newItem = new T();
            if (createIfNotExists)
            {
                await SaveAsync(newItem, filePath);
            }

            return newItem;
        }

        await using FileStream stream = new FileStream(
         file, FileMode.Open, FileAccess.Read, FileShare.Read,
         bufferSize: 4096, useAsync: true);
        return await JsonSerializer.DeserializeAsync<T>(stream, _options.JsonOptions) ?? new T();
    }




    public T Load<T>(bool createIfNotExists = true, string? filePath = null) where T : class, new()
    {

        var file = GetFileName<T>(filePath);
        if (!File.Exists(file))
        {
            var newItem = new T();
            if (createIfNotExists)
            {
                Save(newItem, filePath);
            }
            return newItem;
        }
        using FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read);
        return JsonSerializer.Deserialize<T>(stream, _options.JsonOptions) ?? new T();
    }

    public async Task SaveAsync<T>(T option, string? filePath = null) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(option);
        var file = GetFileName<T>(filePath);
        string? directory = Path.GetDirectoryName(file);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
        // 先写入临时文件，避免写入过程中异常导致原文件损坏
        var tempFile = file + ".tmp";
        try
        {
            await using (FileStream stream = new FileStream(
                tempFile, FileMode.Create, FileAccess.Write, FileShare.None,
                bufferSize: 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, option, _options.JsonOptions);
            }

            // 原子替换/移动到目标文件
            File.Move(tempFile, file, overwrite: true);
        }
        finally
        {
            // 若中途失败，清理残留的临时文件
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    public void Save<T>(T option, string? filePath = null) where T : class
    {
        ArgumentNullException.ThrowIfNull(option);
        var file = GetFileName<T>(filePath);
        string? directory = Path.GetDirectoryName(file);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
        // 先写入临时文件，避免写入过程中异常导致原文件损坏
        var tempFile = file + ".tmp";
        try
        {
            using (FileStream stream = new(tempFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, option, _options.JsonOptions);
            }

            // 原子替换/移动到目标文件
            File.Move(tempFile, file, overwrite: true);
        }
        finally
        {
            // 若中途失败，清理残留的临时文件
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    
    /// <summary>
    /// 计算并返回配置类型 <typeparamref name="T"/> 对应的配置文件完整路径。
    /// </summary>
    /// <typeparam name="T">
    /// 配置对象类型。
    /// 该类型可通过 <see cref="MasterConfigurationAttribute"/> 指定配置文件名；
    /// 若未指定，则默认使用“类型名 + .json”作为文件名。
    /// </typeparam>
    /// <param name="fileFullPath">
    /// 可选的配置文件路径。
    /// <para>
    /// 处理规则如下：
    /// </para>
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// 当参数不为 <see langword="null"/>、不为空白，且为绝对路径时，直接返回该路径。
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// 当参数为空、空白，或不是绝对路径时，不直接使用该值，而是进入默认文件名推导流程。
    /// </description>
    /// </item>
    /// </list>
    /// <para>
    /// 注意：当前实现仅对“绝对路径”进行直接返回处理；
    /// 若传入的是相对路径（例如仅文件名），不会直接采用该值，而是仍然根据类型或特性生成默认文件名。
    /// </para>
    /// </param>
    /// <returns>
    /// 配置文件的完整路径。
    /// <para>
    /// 返回路径的组成规则：
    /// </para>
    /// <list type="number">
    /// <item>
    /// <description>
    /// 若 <paramref name="fileFullPath"/> 是有效绝对路径，则返回该路径。
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// 否则先获取配置文件名：
    /// 优先使用 <see cref="MasterConfigurationAttribute.Name"/>；
    /// 若未标注特性，则使用 <c>{typeof(T).Name}.json</c>。
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// 最后将文件名与基础目录拼接：
    /// 当 <c>_options.BaseDirectory</c> 为空白时，拼接到 <see cref="AppContext.BaseDirectory"/>；
    /// 否则拼接到 <c>AppContext.BaseDirectory + _options.BaseDirectory</c>。
    /// </description>
    /// </item>
    /// </list>
    /// </returns>
    /// <remarks>
    /// 此方法负责统一配置文件路径解析逻辑，避免外部调用方重复处理目录与默认命名规则。
    /// </remarks>
    private string GetFileName<T>(string? fileFullPath = null) where T : class
    {
        // 若调用方明确传入了绝对路径，则认为其已完全指定目标文件位置，直接返回。
        if (!string.IsNullOrWhiteSpace(fileFullPath) && Path.IsPathFullyQualified(fileFullPath))
        {
            return fileFullPath;
        }

        // 读取配置类型上的自定义特性，用于获取显式声明的配置文件名。
        var attribute = typeof(T).GetCustomAttribute<MasterConfigurationAttribute>();

        // 优先使用特性中声明的名称；若未声明，则回退为“类型名.json”。
        var fileName = attribute?.Name ?? $"{typeof(T).Name}.json";

        // 当未配置基础目录时，默认将配置文件放置在应用程序基目录下。
        if (string.IsNullOrWhiteSpace(_options.BaseDirectory))
        {
            return Path.Combine(AppContext.BaseDirectory, fileName);
        }
        else
        {
            // 当配置了基础目录时，将其视为相对于应用程序基目录的子目录。
            return Path.Combine(AppContext.BaseDirectory, _options.BaseDirectory, fileName);
        }
    }
}