using System.Text.Json;
using Master.Configuration.Core;

namespace Master.Configuration.Json;

public sealed class JsonConfigurationStore : FileConfigurationStore
{
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonConfigurationStore(JsonConfigurationStoreOption? options)
        : base(
            options is null
                ? new JsonConfigurationStoreOption().BaseDirectory
                : options.BaseDirectory,
            ".json")
    {
        var resolvedOptions = options ?? new JsonConfigurationStoreOption();
        ArgumentNullException.ThrowIfNull(resolvedOptions.JsonOptions);
        _jsonOptions = resolvedOptions.JsonOptions;
    }

    protected override T? Deserialize<T>(Stream stream) where T : class
    {
        return JsonSerializer.Deserialize<T>(stream, _jsonOptions);
    }

    protected override async Task<T?> DeserializeAsync<T>(Stream stream) where T : class
    {
        return await JsonSerializer.DeserializeAsync<T>(stream, _jsonOptions).ConfigureAwait(false);
    }

    protected override void Serialize<T>(Stream stream, T option) where T : class
    {
        JsonSerializer.Serialize(stream, option, _jsonOptions);
    }

    protected override async Task SerializeAsync<T>(Stream stream, T option) where T : class
    {
        await JsonSerializer.SerializeAsync(stream, option, _jsonOptions).ConfigureAwait(false);
    }
}
