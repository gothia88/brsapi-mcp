using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace BrsApiMcp.Services;

public sealed class BrsApiKeyProvider(
    IHttpContextAccessor httpContextAccessor,
    IConfiguration configuration)
{
    public string GetKey()
    {
        var context = httpContextAccessor.HttpContext;
        if (context is not null)
        {
            if (context.Request.Headers.TryGetValue("X-BrsApi-Key", out var brsHeader))
            {
                var value = brsHeader.ToString().Trim();
                if (value.Length > 0)
                {
                    return value;
                }
            }

            if (context.Request.Headers.TryGetValue("X-Api-Key", out var apiHeader))
            {
                var value = apiHeader.ToString().Trim();
                if (value.Length > 0)
                {
                    return value;
                }
            }

            var authorization = context.Request.Headers.Authorization.ToString().Trim();
            if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
                authorization.Length > "Bearer ".Length)
            {
                return authorization["Bearer ".Length..].Trim();
            }
        }

        var configured = configuration["BRSAPI_KEY"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = Environment.GetEnvironmentVariable("BRSAPI_KEY");
        }

        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                "BrsApi key is missing. Set the BRSAPI_KEY environment variable (stdio/local), " +
                "or send your key in the X-BrsApi-Key header (HTTP mode).");
        }

        return configured.Trim();
    }
}
