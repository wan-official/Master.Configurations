namespace Master.Configuration.Abstractions;

/// <summary>
/// 配置服务接口，提供配置的读取、变更监听与保存能力。
/// </summary>
public interface IConfigurationService
{
    /// <summary>
    /// 获取最新配置（同步方式），使用类型对应的默认配置文件。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <returns>最新的配置实例</returns>
    T Get<T>() where T : class, new();

    /// <summary>
    /// 获取最新配置（同步方式），从指定的配置文件读取。
    /// 适用于同一类型对应多个不同配置文件实例的场景（如多设备/多通道配置）。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <param name="filePath">配置文件路径（绝对路径，或相对于默认配置目录的相对路径）</param>
    /// <returns>最新的配置实例</returns>
    T Get<T>(string filePath) where T : class, new();

    /// <summary>
    /// 获取最新配置（异步方式），使用类型对应的默认配置文件。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <returns>表示异步获取操作的任务，任务结果为最新的配置实例</returns>
    Task<T> GetAsync<T>() where T : class, new();

    /// <summary>
    /// 获取最新配置（异步方式），从指定的配置文件读取。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <param name="filePath">配置文件路径，语义同 <see cref="Get{T}(string)"/></param>
    /// <returns>表示异步获取操作的任务，任务结果为最新的配置实例</returns>
    Task<T> GetAsync<T>(string filePath) where T : class, new();

    /// <summary>
    /// 监听配置变化，当配置发生变更时触发回调。
    /// </summary>
    /// <typeparam name="T">配置实体类型</typeparam>
    /// <param name="action">配置发生变化时的回调操作</param>
    /// <returns>用于取消监听的 <see cref="IDisposable"/> 对象，释放后停止监听</returns>
    IDisposable OnChange<T>(Action<T> action) where T : class;
    void Remove(Type type, object callback);

    /// <summary>
    /// 更新并保存配置（同步方式），使用类型对应的默认配置文件。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <param name="update">对配置实例进行修改的操作 </param>
    /// <returns>操作是否成功</returns>
    bool Save<T>(Action<T>? update) where T : class, new();

    /// <summary>
    /// 更新并保存配置（同步方式），保存到指定的配置文件。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <param name="filePath">配置文件路径，语义同 <see cref="Get{T}(string)"/></param>
    /// <param name="update">对配置实例进行修改的操作 </param>
    /// <returns>操作是否成功</returns>
    bool Save<T>(string filePath, Action<T>? update) where T : class, new();

    /// <summary>
    /// 更新并保存配置（异步方式），使用类型对应的默认配置文件。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <param name="update">对配置实例进行修改的操作</param>
    /// <returns>表示异步保存操作的任务，任务结果为操作是否成功</returns>
    Task<bool> SaveAsync<T>(Action<T>? update) where T : class, new();

    /// <summary>
    /// 更新并保存配置（异步方式），保存到指定的配置文件。
    /// </summary>
    /// <typeparam name="T">配置实体类型，需为引用类型且具有无参构造函数</typeparam>
    /// <param name="filePath">配置文件路径，语义同 <see cref="Get{T}(string)"/></param>
    /// <param name="update">对配置实例进行修改的操作</param>
    /// <returns>表示异步保存操作的任务，任务结果为操作是否成功</returns>
    Task<bool> SaveAsync<T>(string filePath, Action<T>? update) where T : class, new();
}