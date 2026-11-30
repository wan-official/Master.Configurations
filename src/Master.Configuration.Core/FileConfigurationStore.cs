using System.Reflection;
using Master.Configuration.Abstractions;

namespace Master.Configuration.Core;

/// <summary>
/// 为基于文件的配置存储提供统一的路径解析、文件生命周期和原子写入行为。
/// </summary>
public abstract class FileConfigurationStore : IConfigurationStore
{
    private readonly string _baseDirectory;
    private readonly string _defaultFileExtension;

    /// <summary>
    /// 初始化文件配置存储。
    /// </summary>
    /// <param name="baseDirectory">
    /// 配置文件的基础目录。相对目录以应用程序基目录为起点，空值使用应用程序基目录。
    /// </param>
    /// <param name="defaultFileExtension">未指定配置名称时使用的文件扩展名。</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="defaultFileExtension"/> 为空或仅包含空白字符。
    /// </exception>
    protected FileConfigurationStore(string? baseDirectory, string defaultFileExtension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultFileExtension);

        _baseDirectory = ResolveBaseDirectory(baseDirectory);
        _defaultFileExtension = defaultFileExtension.StartsWith('.')
            ? defaultFileExtension
            : $".{defaultFileExtension}";
    }

    /// <inheritdoc />
    public T Load<T>(bool createIfNotExists = true, string? filePath = null) where T : class, new()
    {
        var resolvedFilePath = ResolveFilePath<T>(filePath);
        if (!File.Exists(resolvedFilePath))
        {
            var option = new T();
            if (createIfNotExists)
            {
                Save(option, filePath);
            }

            return option;
        }

        using var stream = new FileStream(
            resolvedFilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: false);

        return Deserialize<T>(stream) ?? new T();
    }

    /// <inheritdoc />
    public async Task<T> LoadAsync<T>(bool createIfNotExists = true, string? filePath = null)
        where T : class, new()
    {
        var resolvedFilePath = ResolveFilePath<T>(filePath);
        if (!File.Exists(resolvedFilePath))
        {
            var option = new T();
            if (createIfNotExists)
            {
                await SaveAsync(option, filePath).ConfigureAwait(false);
            }

            return option;
        }

        await using var stream = new FileStream(
            resolvedFilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);

        return await DeserializeAsync<T>(stream).ConfigureAwait(false) ?? new T();
    }

    /// <inheritdoc />
    public ValueTask<bool> ExistsAsync<T>(string? filePath = null) where T : class
    {
        return ValueTask.FromResult(File.Exists(ResolveFilePath<T>(filePath)));
    }

    /// <inheritdoc />
    public ValueTask DeleteAsync<T>(string? filePath = null) where T : class
    {
        File.Delete(ResolveFilePath<T>(filePath));
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public void Save<T>(T option, string? filePath = null) where T : class
    {
        ArgumentNullException.ThrowIfNull(option);

        var resolvedFilePath = ResolveFilePath<T>(filePath);
        var directory = Path.GetDirectoryName(resolvedFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryFilePath = GetTemporaryFilePath(resolvedFilePath);
        try
        {
            using (var stream = new FileStream(
                       temporaryFilePath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       bufferSize: 4096,
                       useAsync: false))
            {
                Serialize(stream, option);
            }

            File.Move(temporaryFilePath, resolvedFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryFilePath))
            {
                File.Delete(temporaryFilePath);
            }
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync<T>(T option, string? filePath = null) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(option);

        var resolvedFilePath = ResolveFilePath<T>(filePath);
        var directory = Path.GetDirectoryName(resolvedFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryFilePath = GetTemporaryFilePath(resolvedFilePath);
        try
        {
            await using (var stream = new FileStream(
                             temporaryFilePath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             bufferSize: 4096,
                             useAsync: true))
            {
                await SerializeAsync(stream, option).ConfigureAwait(false);
            }

            File.Move(temporaryFilePath, resolvedFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryFilePath))
            {
                File.Delete(temporaryFilePath);
            }
        }
    }

    /// <summary>
    /// 从文件流中同步反序列化配置。
    /// </summary>
    /// <typeparam name="T">配置对象类型。</typeparam>
    /// <param name="stream">只读配置文件流。</param>
    /// <returns>反序列化结果，可能为 <see langword="null"/>。</returns>
    protected abstract T? Deserialize<T>(Stream stream) where T : class, new();

    /// <summary>
    /// 从文件流中异步反序列化配置。
    /// </summary>
    /// <typeparam name="T">配置对象类型。</typeparam>
    /// <param name="stream">只读配置文件流。</param>
    /// <returns>反序列化结果，可能为 <see langword="null"/>。</returns>
    protected abstract Task<T?> DeserializeAsync<T>(Stream stream) where T : class, new();

    /// <summary>
    /// 将配置对象同步序列化到文件流。
    /// </summary>
    /// <typeparam name="T">配置对象类型。</typeparam>
    /// <param name="stream">可写配置文件流。</param>
    /// <param name="option">配置对象。</param>
    protected abstract void Serialize<T>(Stream stream, T option) where T : class;

    /// <summary>
    /// 将配置对象异步序列化到文件流。
    /// </summary>
    /// <typeparam name="T">配置对象类型。</typeparam>
    /// <param name="stream">可写配置文件流。</param>
    /// <param name="option">配置对象。</param>
    /// <returns>表示异步序列化操作的任务。</returns>
    protected abstract Task SerializeAsync<T>(Stream stream, T option) where T : class;

    private string ResolveFilePath<T>(string? filePath) where T : class
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            return ResolvePath(filePath);
        }

        var attribute = typeof(T).GetCustomAttribute<MasterConfigurationAttribute>();
        var fileName = !string.IsNullOrWhiteSpace(attribute?.Name)
            ? attribute.Name
            : $"{typeof(T).Name}{_defaultFileExtension}";

        return ResolvePath(fileName);
    }

    private string ResolvePath(string path)
    {
        return Path.GetFullPath(
            Path.IsPathFullyQualified(path)
                ? path
                : Path.Combine(_baseDirectory, path));
    }

    private static string ResolveBaseDirectory(string? baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            return AppContext.BaseDirectory;
        }

        return Path.GetFullPath(
            Path.IsPathFullyQualified(baseDirectory)
                ? baseDirectory
                : Path.Combine(AppContext.BaseDirectory, baseDirectory));
    }

    private static string GetTemporaryFilePath(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath)
            ?? throw new InvalidOperationException($"无法确定配置文件目录: {filePath}");
        var fileName = Path.GetFileName(filePath);

        return Path.Combine(directory, $".{fileName}.{Path.GetRandomFileName()}.tmp");
    }
}
