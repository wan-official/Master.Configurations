namespace Master.Configuration.Abstractions;

/// <summary>
/// 定义配置存储的统一访问接口。
/// 用于对强类型配置对象进行加载、保存、判断存在性以及删除等操作，
/// 同时提供异步与同步两种调用方式，便于在不同场景（如启动初始化、UI 交互等）下灵活使用。
/// </summary>
public interface IConfigurationStore
{

    /// <summary>
    /// 同步加载指定类型的配置对象。
    /// 行为与 <see cref="LoadAsync{T}"/> 一致，但以阻塞方式执行，
    /// 适用于不便使用异步调用的场景，需注意可能带来的线程阻塞问题。
    /// </summary>
    /// <typeparam name="T">
    /// 配置对象的类型，必须是引用类型且具有公共无参构造函数（<c>class, new()</c>）。
    /// </typeparam>
    /// <param name="createIfNotExists">如果配置文件不存在，是否将新建的配置对象保存到存储中。</param>
    /// <param name="filePath">
    /// 可选的配置文件路径（绝对路径或相对于配置目录的相对路径）。
    /// 为 <c>null</c> 时使用基于类型（或 <c>MasterConfigurationAttribute</c>）推导出的默认文件名。
    /// </param>
    /// <returns>加载后的配置对象实例。</returns>
    T Load<T>(bool createIfNotExists = true, string? filePath = null) where T : class, new();

    /// <summary>
    /// 异步加载指定类型的配置对象。
    /// 若对应的配置数据不存在，实现类通常应返回一个使用默认无参构造函数创建的新实例
    /// </summary>
    /// <typeparam name="T">配置对象的类型，必须是引用类型且具有公共无参构造函数（<c>class, new()</c>）。</typeparam>
    /// <param name="createIfNotExists">如果配置文件不存在，是否将新建的配置对象保存到存储中。</param>
    /// <param name="filePath">可选的配置文件路径，语义同 <see cref="Load{T}"/>。</param>
    /// <returns>表示异步加载操作的任务，任务结果为反序列化/加载后的配置对象实例及其存在性标志。</returns>
    Task<T> LoadAsync<T>(bool createIfNotExists = true, string? filePath = null) where T : class, new();

    /// <summary>
    /// 异步判断指定类型的配置数据是否已经存在（如对应的配置文件是否存在）。
    /// </summary>
    /// <typeparam name="T">要检查的配置对象类型，必须是引用类型（<c>class</c>）。</typeparam>
    /// <param name="filePath">可选的配置文件路径，语义同 <see cref="Load{T}"/>。</param>
    /// <returns>
    /// 一个 <see cref="ValueTask{TResult}"/>，其结果为
    /// <see langword="true"/> 表示配置数据已存在，<see langword="false"/> 表示不存在。
    /// </returns>
    ValueTask<bool> ExistsAsync<T>(string? filePath = null) where T : class;

    /// <summary>
    /// 异步删除指定类型对应的配置数据。
    /// 若对应的数据不存在，实现类应视为无操作（不应抛出异常）。
    /// </summary>
    /// <typeparam name="T">要删除的配置对象类型，必须是引用类型（<c>class</c>）。</typeparam>
    /// <param name="filePath">可选的配置文件路径，语义同 <see cref="Load{T}"/>。</param>
    /// <returns>表示异步删除操作的 <see cref="ValueTask"/>。</returns>
    ValueTask DeleteAsync<T>(string? filePath = null) where T : class;


    /// <summary>
    /// 同步保存指定的配置对象。
    /// 行为与 <see cref="SaveAsync{T}(T, string?)"/> 一致，但以阻塞方式执行。
    /// </summary>
    /// <typeparam name="T">配置对象的类型，必须是引用类型（<c>class</c>）。</typeparam>
    /// <param name="option">需要保存的配置对象实例，不应为 <see langword="null"/>。</param>
    /// <param name="filePath">可选的配置文件路径，语义同 <see cref="Load{T}"/>。</param>
    void Save<T>(T option, string? filePath = null) where T : class;

    /// <summary>
    /// 异步保存指定的配置对象。
    /// 实现类应根据类型 <typeparamref name="T"/>（或指定的 <paramref name="filePath"/>）确定存储位置，
    /// 并将 <paramref name="option"/> 的内容持久化。
    /// </summary>
    /// <typeparam name="T">
    /// 配置对象的类型，必须是引用类型且具有公共无参构造函数（<c>class, new()</c>）。
    /// </typeparam>
    /// <param name="option">需要保存的配置对象实例，不应为 <see langword="null"/>。</param>
    /// <param name="filePath">可选的配置文件路径，语义同 <see cref="Load{T}"/>。</param>
    /// <returns>表示异步保存操作的任务。</returns>
    Task SaveAsync<T>(T option, string? filePath = null) where T : class, new();
}