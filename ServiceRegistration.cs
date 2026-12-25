using BrsApiMcp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BrsApiMcp;

public static class ServiceRegistration
{
    public static IServiceCollection AddBrsApiServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<BrsApiKeyProvider>();
        services.AddSingleton<BrsApiCache>();
        services.AddSingleton<BrsApiRateLimiter>();
        services.AddHttpClient<BrsApiClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(45);
        });

        return services;
    }
}
