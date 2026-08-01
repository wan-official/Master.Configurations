namespace Master.Configuration.Abstractions
{
    /// <summary>
    /// 定义配置缓存的核心操作接口。
    /// 用于在内存中以强类型方式存储和管理配置对象实例,避免每次访问配置时都重新读取
    /// 底层配置源(如文件、数据库、远程配置中心等),从而提升配置读取的性能。
    /// 每种配置类型 <c>T</c> 在缓存中只保留一个实例；
    /// 若同一类型对应多个不同的配置文件（通过 <paramref name="key"/> 区分），
    /// 则每个 <paramref name="key"/> 均维护独立的缓存实例。
    /// </summary>
    public interface IConfigurationCache
    {
        /// <summary>
        /// 获取缓存中指定类型的配置对象。
        /// </summary>
        /// <typeparam name="T">配置对象的类型,必须为引用类型(class)。</typeparam>
        /// <param name="key">
        /// 用于区分同一类型不同配置文件的缓存键（通常为文件路径）。
        /// 为 <c>null</c> 时表示默认配置文件。
        /// </param>
        /// <returns>
        /// 若缓存中存在类型为 <typeparamref name="T"/> 的配置对象,则返回该实例;
        /// 否则返回 <c>null</c>。
        /// </returns>
        T? Get<T>(string? key = null) where T : class;

        /// <summary>
        /// 尝试获取缓存中指定类型的配置对象,避免因不存在而产生异常。
        /// </summary>
        /// <typeparam name="T">配置对象的类型,必须为引用类型(class)。</typeparam>
        /// <param name="value">
        /// 输出参数。若获取成功,则返回缓存中的配置对象实例;若获取失败,则为 <c>null</c>。
        /// </param>
        /// <param name="key">用于区分同一类型不同配置文件的缓存键。</param>
        /// <returns>
        /// 如果缓存中存在类型为 <typeparamref name="T"/> 的配置对象,则为 <c>true</c>;
        /// 否则为 <c>false</c>。
        /// </returns>
        bool TryGet<T>(out T? value, string? key = null) where T : class;

        /// <summary>
        /// 将指定类型的配置对象写入(或更新)缓存。
        /// 若缓存中已存在同类型（及相同 <paramref name="key"/>）的配置对象,则该操作会覆盖原有实例。
        /// </summary>
        /// <typeparam name="T">配置对象的类型,必须为引用类型(class)。</typeparam>
        /// <param name="value">要缓存的配置对象实例。</param>
        /// <param name="key">用于区分同一类型不同配置文件的缓存键。</param>
        void Set<T>(T value, string? key = null) where T : class;

        /// <summary>
        /// 判断缓存中是否已存在指定类型的配置对象。
        /// </summary>
        /// <typeparam name="T">配置对象的类型,必须为引用类型(class)。</typeparam>
        /// <param name="key">用于区分同一类型不同配置文件的缓存键。</param>
        /// <returns>
        /// 如果缓存中包含类型为 <typeparamref name="T"/> 的配置对象,则为 <c>true</c>;
        /// 否则为 <c>false</c>。
        /// </returns>
        bool Contains<T>(string? key = null) where T : class;

        /// <summary>
        /// 从缓存中移除指定类型的配置对象。
        /// 如果该类型（及 <paramref name="key"/>）的配置对象在缓存中不存在,则该操作不会产生任何效果,也不会抛出异常。
        /// </summary>
        /// <typeparam name="T">配置对象的类型,必须为引用类型(class)。</typeparam>
        /// <param name="key">用于区分同一类型不同配置文件的缓存键。</param>
        void Remove<T>(string? key = null) where T : class;

        /// <summary>
        /// 清空缓存中的所有配置对象,将缓存恢复为初始的空状态。
        /// </summary>
        void Clear();
    }
}