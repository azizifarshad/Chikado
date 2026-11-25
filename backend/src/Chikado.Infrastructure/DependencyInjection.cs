using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

        return services;
    }
}
