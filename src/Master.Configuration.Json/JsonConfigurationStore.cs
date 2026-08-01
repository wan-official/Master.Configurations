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
    /// 计算配置文件的完整路径。
    /// 若指定了 <paramref name="filePath"/>：
    /// - 为绝对路径时直接使用；
    /// - 为相对路径（如仅文件名）时，视为相对于默认配置目录（AppContext.BaseDirectory/configs）。
    /// 否则回退到基于类型（或 <see cref="MasterConfigurationAttribute"/>）推导的默认文件名。
    /// </summary>
    private  string GetFileName<T>(string? filePath = null) where T : class
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            return Path.IsPathRooted(filePath)
                ? filePath
                : Path.Combine(AppContext.BaseDirectory, _options.BaseDirectory,  filePath);
        }

        var attribute = typeof(T).GetCustomAttribute<MasterConfigurationAttribute>();
        var fileName = attribute?.Name ?? $"{typeof(T).Name}.json";
        return Path.Combine(AppContext.BaseDirectory,"configs",  fileName);
    }
}