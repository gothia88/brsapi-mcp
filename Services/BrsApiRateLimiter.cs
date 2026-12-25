using System.Collections.Concurrent;

namespace BrsApiMcp.Services;

public sealed class BrsApiRateLimiter
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastRequest = new(StringComparer.Ordinal);
    private readonly TimeSpan _minInterval;

    public BrsApiRateLimiter()
    {
        var configured = Environment.GetEnvironmentVariable("BRSAPI_MIN_INTERVAL_MS");
        var milliseconds = int.TryParse(configured, out var parsed) && parsed >= 0 ? parsed : 300;
        _minInterval = TimeSpan.FromMilliseconds(milliseconds);
    }

    public async Task WaitAsync(string keyHash, CancellationToken cancellationToken)
    {
        var gate = _gates.GetOrAdd(keyHash, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_lastRequest.TryGetValue(keyHash, out var last))
            {
                var elapsed = DateTimeOffset.UtcNow - last;
                var remaining = _minInterval - elapsed;
                if (remaining > TimeSpan.Zero)
                {
                    await Task.Delay(remaining, cancellationToken).ConfigureAwait(false);
                }
            }

            _lastRequest[keyHash] = DateTimeOffset.UtcNow;
        }
        finally
        {
            gate.Release();
        }
    }
}
