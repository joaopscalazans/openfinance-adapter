using Application.Abstractions.Common;
using Application.Abstractions.Providers;
using Application.Abstractions.Session;
using Infrastructure.Common;
using Infrastructure.Persistence;
using Infrastructure.Pluggy.Options;
using Infrastructure.Providers.Pluggy;
using Infrastructure.Providers.Pluggy.Authentication;
using Infrastructure.Session;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var redirectBaseUrl = configuration["Connection:RedirectBaseUrl"];
        if (string.IsNullOrWhiteSpace(redirectBaseUrl))
        {
            throw new InvalidOperationException(
                "Configuration value 'Connection:RedirectBaseUrl' is required.");
        }

        RedirectUrlBuilder redirectUrlBuilder;
        try
        {
            redirectUrlBuilder = new RedirectUrlBuilder(redirectBaseUrl);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                "Configuration value 'Connection:RedirectBaseUrl' must be an absolute HTTP or HTTPS URL without a query or fragment.",
                exception);
        }

        services.AddPersistence(configuration);
        services.AddSingleton<ISessionIdGenerator, SessionIdGenerator>();
        services.AddSingleton<IRedirectUrlBuilder>(redirectUrlBuilder);
        services.AddScoped<IConnectionSessionRepository, ConnectionSessionRepository>();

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
        services.AddHttpClient<PluggyConnectionProvider>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<PluggyOptions>>().Value;
            httpClient.BaseAddress = new Uri(options.BaseUrl);
        });

        var redisConnectionString = configuration.GetConnectionString("Redis") ?? string.Empty;
        var redisMultiplexer = new Lazy<IConnectionMultiplexer>(
            () => ConnectionMultiplexer.Connect(redisConnectionString));
        services.AddSingleton<IConnectionMultiplexer>(_ => redisMultiplexer.Value);

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
            options.InstanceName = "OpenFinance:";
            options.ConnectionMultiplexerFactory = () => Task.FromResult(redisMultiplexer.Value);
        });

        services.AddScoped<IAtomicConnectionSessionStore, RedisAtomicConnectionSessionStore>();

        services.AddScoped<IPluggyAuthService>(sp =>
        {
            var inner = sp.GetRequiredService<PluggyAuthService>();
            var cache = sp.GetRequiredService<IDistributedCache>();
            return new CachedPluggyAuthService(inner, cache);
        });
        services.AddScoped<IConnectionProvider>(
            sp => sp.GetRequiredService<PluggyConnectionProvider>());
        services.AddScoped<IPluggyWebhookSignatureValidator, PluggyWebhookSignatureValidator>();

        return services;
    }
}
