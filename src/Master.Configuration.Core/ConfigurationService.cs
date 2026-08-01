using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using Master.Configuration.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Master.Configuration.Core;


public class ConfigurationService : IConfigurationService
{
    private readonly SemaphoreSlim _locker;
    private readonly ConcurrentDictionary<Type, ImmutableArray<object>> _callbacks;
    private readonly IConfigurationCache _cache;
    private readonly IConfigurationStore _store;

    // 保留注入 IConfigurationCache：保证可测试性、可替换性
    // 但不再要求它是 Keyed 服务，由调用方（DI 注册扩展）决定生命周期与实例归属
    public ConfigurationService(IConfigurationCache cache, IConfigurationStore store)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _locker = new SemaphoreSlim(1, 1);
        _callbacks = new ConcurrentDictionary<Type, ImmutableArray<object>>();
    }

    public ConfigurationService(IConfigurationStore store)
        : this(new ConfigurationCache(), store)
    {
    }

    public T Get<T>() where T : class, new() => Get<T>(null);

    public T Get<T>(string? filePath) where T : class, new()
    {
        if (_cache.TryGet<T>(out T? cachedValue, filePath) && cachedValue is not null)
        {
            return cachedValue;
        }
        else
        {
            _locker.Wait();
            try
            {
                return GetOrLoadCore<T>(true, filePath);
            }

            finally
            {
                _locker.Release();
            }



        }
    }

    public Task<T> GetAsync<T>() where T : class, new() => GetAsync<T>(filePath: null);


    public async Task<T> GetAsync<T>(string? filePath) where T : class, new()
    {
        if (_cache.TryGet<T>(out T? cachedValue, filePath) && cachedValue is not null)
        {
            return cachedValue;
        }
        else
        {
            await _locker.WaitAsync();
            try
            {

                return await GetOrLoadCoreAsync<T>(false, filePath);
            }
            finally
            {
                _locker.Release();
            }
        }
    }


    public IDisposable OnChange<T>(Action<T> action) where T : class
    {
        ArgumentNullException.ThrowIfNull(action, nameof(action));
        _callbacks.AddOrUpdate(
       typeof(T),
       _ => [action],
       (_, existing) => existing.Add(action));
        return new ConfigChangedSubscription(this, typeof(T), action);
    }

    public void Remove(Type type, object callback)
    {
        bool needRemove = false;//判断是否要移除type对应的key
        _callbacks.AddOrUpdate(
       type,
       _ => { needRemove = true; return []; },
       (_, existing) => existing.Remove(callback));
        if (needRemove)
        {
            _callbacks.TryRemove(type, out _);
        }

    }


    private void Notify<T>(T option) where T : class
    {
        if (!_callbacks.TryGetValue(typeof(T), out var callbacks))
            return;

        foreach (var callback in callbacks)
        {
            try
            {
                ((Action<T>)callback)(option);
            }
            catch (Exception ex)
            {

                Trace.TraceError($"[ConfigurationService.Notify<{typeof(T).Name}>] 保存配置失败: {ex}");
            }
        }
    }

    public Task<bool> SaveAsync<T>(Action<T>? update) where T : class, new() => SaveAsync<T>((string?)null, update);

    //public Task<bool> SaveAsync<T>(string filePath, Action<T>? update) where T : class, new()
    //{
    //    ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
    //    return SaveAsync<T>((string?)filePath, update);
    //}

    public async Task<bool> SaveAsync<T>(string? filePath, Action<T>? update) where T : class, new()
    {
        if (update is null) return false;
        T option;
        await _locker.WaitAsync();
        try
        {

            option = await GetOrLoadCoreAsync<T>(false, filePath);

            update(option);
            await _store.SaveAsync(option, filePath);
            //Notify(option);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"[ConfigurationService.SaveAsync<{typeof(T).Name}>] 保存配置失败: {ex}");
            return false;
        }
        finally { _locker.Release(); }
        Notify(option);// 锁外通知，避免回调重入导致死锁
        return true;
    }

    public bool Save<T>(Action<T>? update) where T : class, new() => Save<T>((string?)null, update);

    //public bool Save<T>(string filePath, Action<T>? update) where T : class, new()
    //{
    //    ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
    //    return Save<T>((string?)filePath, update);
    //}

    public bool Save<T>(string? filePath, Action<T>? update) where T : class, new()
    {
        if (update is null) return false;
        T option;
        _locker.Wait();
        try
        {
            option = GetOrLoadCore<T>(false, filePath);
            update(option);
            _store.Save(option, filePath);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"[ConfigurationService.Save<{typeof(T).Name}>] 保存配置失败: {ex}");
            return false;
        }
        finally { _locker.Release(); }
        Notify(option);
        return true;
    }

    // 内部使用，调用前必须已持有 _locker，不再重复加锁
    private T GetOrLoadCore<T>(bool createIfNotExists = true, string? filePath = null) where T : class, new()
    {
        if (_cache.TryGet<T>(out T? cachedValue, filePath) && cachedValue is not null)
            return cachedValue;

        var option = _store.Load<T>(createIfNotExists, filePath);
        _cache.Set(option, filePath);
        return option;
    }


    private async Task<T> GetOrLoadCoreAsync<T>(bool createIfNotExists = true, string? filePath = null) where T : class, new()
    {
        if (_cache.TryGet<T>(out T? cachedValue, filePath) && cachedValue is not null)
            return cachedValue;

        var option = await _store.LoadAsync<T>(createIfNotExists, filePath);
        _cache.Set(option, filePath);
        return option;
    }
}