using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace BrsApiMcp.Services;

public sealed class BrsApiClient(
    HttpClient httpClient,
    BrsApiKeyProvider keyProvider,
    BrsApiCache cache,
    BrsApiRateLimiter rateLimiter,
    ILogger<BrsApiClient> logger)
{
    private const string BaseUrl = "https://api.brsapi.ir";
    private const string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    public async Task<string> GetAsync(
        string path,
        IReadOnlyDictionary<string, string?> parameters,
        TimeSpan cacheTtl,
        bool refresh = false,
        CancellationToken cancellationToken = default)
    {
        var apiKey = keyProvider.GetKey();
        var keyHash = Hash(apiKey);
        var canonicalParameters = BuildCanonicalQuery(parameters);
        var cacheKey = Hash($"{keyHash}|{path}|{canonicalParameters}");

        if (!refresh && cache.TryGet(cacheKey, out var cached))
        {
            logger.LogInformation("Cache hit for {Path} {Parameters}", path, canonicalParameters);
            return cached;
        }

        await rateLimiter.WaitAsync(keyHash, cancellationToken);

        var query = string.IsNullOrEmpty(canonicalParameters)
            ? $"key={Uri.EscapeDataString(apiKey)}"
            : $"key={Uri.EscapeDataString(apiKey)}&{canonicalParameters}";

        var requestUri = $"{BaseUrl}{path}?{query}";
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");

        logger.LogInformation("Requesting {Path} from BrsApi", path);

        using var response = await httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("BrsApi {Path} failed with HTTP {StatusCode}", path, (int)response.StatusCode);
            throw new BrsApiException((int)response.StatusCode, body);
        }

        if (cacheTtl > TimeSpan.Zero)
        {
            cache.Set(cacheKey, body, cacheTtl);
        }

        return body;
    }

    private static string BuildCanonicalQuery(IReadOnlyDictionary<string, string?> parameters)
    {
        return string.Join("&", parameters
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!.Trim())}"));
    }

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
