using GigLog.Application;
using GigLog.Application.Artists;
using GigLog.Application.Common;
using GigLog.Application.Gigs;
using GigLog.Application.Stats;
using GigLog.Application.Venues;
using GigLog.UnitTests.Fakes;

using Microsoft.Extensions.DependencyInjection;

namespace GigLog.UnitTests.Application;

public class DependencyInjectionTests
{
    [Fact]
    public void EveryServiceCanBeResolvedOnceTheRepositoriesAreRegistered()
    {
        var services = new ServiceCollection().AddApplication();
        services.AddSingleton<IArtistRepository, FakeArtistRepository>();
        services.AddSingleton<IVenueRepository, FakeVenueRepository>();
        services.AddSingleton<IGigRepository, FakeGigRepository>();
        services.AddSingleton<IStatsRepository, FakeStatsRepository>();
        services.AddSingleton<IUnitOfWork, FakeUnitOfWork>();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ArtistService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VenueService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<GigService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<StatsService>());
    }
}
