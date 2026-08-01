using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Master.Configuration.Abstractions;

namespace Master.Configuration.Core;

public sealed class ConfigurationCache : IConfigurationCache
{
    // 组合键：Type + 可选的 key（通常为文件路径），用于区分同一类型不同配置文件的实例
    private readonly record struct CacheKey(Type Type, string Key);

    private readonly ConcurrentDictionary<CacheKey, object> _cache = new();

    private static CacheKey BuildKey<T>(string? key) => new(typeof(T), key ?? string.Empty);

    public T? Get<T>(string? key = null) where T : class
    {
        if (_cache.TryGetValue(BuildKey<T>(key), out var value))
        {
            return (T)value!;
        }
        return null;
    }

    public bool TryGet<T>([MaybeNullWhen(false)] out T? value, string? key = null) where T : class
    {
        bool res = _cache.TryGetValue(BuildKey<T>(key), out var tempValue);
        value = (T?)tempValue;
        return res;
    }

    public void Set<T>(T value, string? key = null) where T : class
    {
        _cache.AddOrUpdate(BuildKey<T>(key), value, (_, _) => value);
    }

    public bool Contains<T>(string? key = null) where T : class
    {
        return _cache.ContainsKey(BuildKey<T>(key));
    }

    public void Remove<T>(string? key = null) where T : class
    {
        _cache.TryRemove(BuildKey<T>(key), out _);
    }

    public void Clear()
    {
        _cache.Clear();
    }
}