using Chikado.Application.Auth.Interfaces;
using Chikado.Infrastructure.Auth;
using Chikado.Infrastructure.Auth.Options;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Chikado.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var postgresConnection = configuration.GetConnectionString("Postgres");
        services.AddDbContext<ChikadoDbContext>(options =>
        {
            options.UseNpgsql(postgresConnection ?? "Host=localhost;Database=chikado;Username=chikado;Password=chikado")
                .UseSnakeCaseNamingConvention();
        });

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SmsOptions>(configuration.GetSection(SmsOptions.SectionName));

        var redisConnection = configuration.GetConnectionString("Redis");
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(string.IsNullOrWhiteSpace(redisConnection) ? "localhost:6379" : redisConnection);
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddScoped<IOtpService, RedisOtpService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();

        var smsProvider = configuration.GetValue<string>($"{SmsOptions.SectionName}:Provider");
        if (string.Equals(smsProvider, "Melipayamak", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<ISmsSender, MelipayamakSmsSender>();
        }
        else
        {
            services.AddScoped<ISmsSender, MockSmsSender>();
        }

        return services;
    }
}
