using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace BrsApiMcp.Services;

public sealed class BrsApiCache
{
    private readonly ConcurrentDictionary<string, CacheEntry> _memory = new(StringComparer.Ordinal);
    private readonly string? _cacheDirectory;
    private readonly bool _diskEnabled;

    public BrsApiCache()
    {
        var disable = Environment.GetEnvironmentVariable("BRSAPI_DISABLE_DISK_CACHE");
        _diskEnabled = !(string.Equals(disable, "1", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(disable, "true", StringComparison.OrdinalIgnoreCase));

        var directory = Environment.GetEnvironmentVariable("BRSAPI_CACHE_DIR");
        if (string.IsNullOrWhiteSpace(directory))
        {
            directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BrsApiMcp",
                "cache");
        }

        _cacheDirectory = directory;

        if (_diskEnabled)
        {
            try
            {
                Directory.CreateDirectory(_cacheDirectory);
            }
            catch
            {
                _diskEnabled = false;
            }
        }
    }

    public bool TryGet(string key, out string body)
    {
        var now = DateTimeOffset.UtcNow;

        if (_memory.TryGetValue(key, out var entry))
        {
            if (entry.ExpiresAt > now)
            {
                body = entry.Body;
                return true;
            }

            _memory.TryRemove(key, out _);
        }

        if (_diskEnabled)
        {
            try
            {
                var path = GetPath(key);
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path, Encoding.UTF8);
                    var diskEntry = JsonSerializer.Deserialize<DiskEntry>(json);
                    if (diskEntry is not null)
                    {
                        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(diskEntry.ExpiresAtUnix);
                        if (expiresAt > now)
                        {
                            _memory[key] = new CacheEntry(diskEntry.Body, expiresAt);
                            body = diskEntry.Body;
                            return true;
                        }

                        File.Delete(path);
                    }
                }
            }
            catch
            {
                // Cache failures must never break the API call.
            }
        }

        body = string.Empty;
        return false;
    }

    public void Set(string key, string body, TimeSpan ttl)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(ttl);
        _memory[key] = new CacheEntry(body, expiresAt);

        if (!_diskEnabled)
        {
            return;
        }

        try
        {
            var path = GetPath(key);
            var tempPath = path + ".tmp";
            var json = JsonSerializer.Serialize(new DiskEntry(expiresAt.ToUnixTimeSeconds(), body));
            File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            // Cache failures must never break the API call.
        }
    }

    private string GetPath(string key) => Path.Combine(_cacheDirectory!, key + ".json");

    private sealed record CacheEntry(string Body, DateTimeOffset ExpiresAt);

    private sealed record DiskEntry(long ExpiresAtUnix, string Body);
}
