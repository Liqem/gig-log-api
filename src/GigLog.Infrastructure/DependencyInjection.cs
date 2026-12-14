using GigLog.Application.Artists;
using GigLog.Application.Common;
using GigLog.Application.Gigs;
using GigLog.Application.Stats;
using GigLog.Application.Venues;
using GigLog.Infrastructure.Persistence;
using GigLog.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GigLog.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "GigLog";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>().BindConfiguration(DatabaseOptions.SectionName);

        // The connection string is read when the context is first needed, not at registration,
        // so tests can supply it through configuration after the app is built.
        services.AddDbContext<GigLogDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");
            Configure(options, connectionString);
        });

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<GigLogDbContext>());
        services.AddScoped<IArtistRepository, ArtistRepository>();
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<IGigRepository, GigRepository>();
        services.AddScoped<IStatsRepository, StatsRepository>();

        services.AddHealthChecks().AddDbContextCheck<GigLogDbContext>("database");
        return services;
    }

    internal static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
}
