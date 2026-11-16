using Infrastructure.Pluggy.Options;
using Infrastructure.Providers.Pluggy.Authentication;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PluggyOptions>()
            .Bind(configuration.GetSection(PluggyOptions.SectionName))
            .PostConfigure(options =>
            {
                if (string.IsNullOrWhiteSpace(options.ClientId))
                {
                    options.ClientId = configuration["CLIENT_ID"]
                                       ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(options.ClientSecret))
                {
                    options.ClientSecret = configuration["CLIENT_SECRET"]
                                           ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(options.BaseUrl))
                {
                    options.BaseUrl = configuration["BASE_URL"]  
                                      ?? string.Empty;
                } 
            });
        services.AddHttpClient<PluggyAuthService>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<PluggyOptions>>().Value;
            httpClient.BaseAddress = new Uri(options.BaseUrl);
        });

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis") ?? string.Empty;
            options.InstanceName = "OpenFinance:";
        });
        

        services.AddScoped<IPluggyAuthService>(sp =>
        {
            var inner = sp.GetRequiredService<PluggyAuthService>();
            var cache = sp.GetRequiredService<IDistributedCache>();
            return new CachedPluggyAuthService(inner, cache);
        });

        return services;
    }
}
