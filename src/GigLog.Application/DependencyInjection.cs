using FluentValidation;

using GigLog.Application.Artists;
using GigLog.Application.Gigs;
using GigLog.Application.Stats;
using GigLog.Application.Venues;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GigLog.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssemblyContaining<ArtistRequestValidator>(ServiceLifetime.Singleton);
        services.AddScoped<ArtistService>();
        services.AddScoped<VenueService>();
        services.AddScoped<GigService>();
        services.AddScoped<StatsService>();
        return services;
    }
}
