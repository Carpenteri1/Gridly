using Gridly.Models;
using Microsoft.AspNetCore.RateLimiting;

namespace Gridly.Configuration;

public static class RateLimiterPolicySettings
{
    public const string VersionProviderPolicy = "version";
    public const string WeatherProviderPolicy = "weather";
    public const string RemoteKeyProviderPolicy = "remoteKeyProvider";
    public const string ProviderKeySavePolicy = "providerKeySave";

    public static async Task<IServiceCollection> AddTokenBucketRateLimiter(this IServiceCollection services) {

        var versionRate = new VersionRateLimiterModel();
        var weatherRate = new WeatherRateLimiterModel();
        var keyProviderRate = new KeyProviderRateLimiterModel();
        var providerKeySaveRate = new ProviderKeySaveRateLimiterModel();

        services.AddRateLimiter(_ => _
            .AddTokenBucketLimiter(VersionProviderPolicy, opt =>
            {
                opt.TokenLimit = versionRate.Limit;
                opt.QueueLimit = versionRate.QueueLimit;
                opt.ReplenishmentPeriod = versionRate.Window;
                opt.TokensPerPeriod = versionRate.TokensPerPeriod;
                opt.AutoReplenishment = true;
            })
            .AddTokenBucketLimiter(WeatherProviderPolicy, opt =>
            {
                opt.TokenLimit = weatherRate.Limit;
                opt.QueueLimit = weatherRate.QueueLimit;
                opt.ReplenishmentPeriod = weatherRate.Window;
                opt.TokensPerPeriod = weatherRate.TokensPerPeriod;
                opt.AutoReplenishment = true;
            })
            .AddTokenBucketLimiter(RemoteKeyProviderPolicy, opt =>
            {
                opt.TokenLimit = keyProviderRate.Limit;
                opt.QueueLimit = keyProviderRate.QueueLimit;
                opt.ReplenishmentPeriod = keyProviderRate.Window;
                opt.TokensPerPeriod = keyProviderRate.TokensPerPeriod;
                opt.AutoReplenishment = true;
            })
            .AddTokenBucketLimiter(ProviderKeySavePolicy, opt =>
            {
                opt.TokenLimit = providerKeySaveRate.Limit;
                opt.QueueLimit = providerKeySaveRate.QueueLimit;
                opt.ReplenishmentPeriod = providerKeySaveRate.Window;
                opt.TokensPerPeriod = providerKeySaveRate.TokensPerPeriod;
                opt.AutoReplenishment = true;
            }));
        
        return services;
    }
    
    public static IApplicationBuilder UseTokenBucketRateLimiter(this IApplicationBuilder app)
    {
        app.UseRateLimiter();
        app.UseMiddleware<TokenBucketRateLimiterMiddleware>();
        return app;
    }
}