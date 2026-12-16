using System.Net;
using System.Net.Http.Json;

using GigLog.Application.Common;
using GigLog.Application.Gigs;
using GigLog.Domain;
using GigLog.Infrastructure.Persistence;
using GigLog.Infrastructure.Persistence.Seeding;

using Microsoft.Extensions.DependencyInjection;

namespace GigLog.IntegrationTests;

public class InfrastructureTests(GigLogApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task HealthCheckReportsHealthyWhenTheDatabaseIsReachable()
    {
        var response = await Client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OpenApiDocumentDescribesTheEndpoints()
    {
        var document = await Client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        Assert.Contains("\"/api/gigs\"", document, StringComparison.Ordinal);
        Assert.Contains("\"/api/stats\"", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SampleDataIsSeededOnceOnly()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GigLogDbContext>();

        Assert.True(await SampleData.SeedAsync(db, CancellationToken.None));
        Assert.False(await SampleData.SeedAsync(db, CancellationToken.None));

        var gigs = await Client.GetFromJsonAsync<PagedResult<GigResponse>>("/api/gigs");
        Assert.Equal(8, gigs!.TotalCount);
    }

    [Fact]
    public async Task ADuplicateThatSlipsPastTheServiceCheckIsStillAConflict()
    {
        // Simulates two requests racing: both pass the "name is free" check, the database index stops the second.
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GigLogDbContext>();
        db.Artists.Add(new Artist("Twin"));
        db.Artists.Add(new Artist("TWIN"));

        await Assert.ThrowsAsync<ConflictException>(() => ((IUnitOfWork)db).SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task ADuplicateVenueThatSlipsPastTheServiceCheckIsStillAConflict()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GigLogDbContext>();
        db.Venues.Add(new Venue("Hall", "Leeds"));
        db.Venues.Add(new Venue("HALL", "leeds"));

        await Assert.ThrowsAsync<ConflictException>(() => ((IUnitOfWork)db).SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task DeletingAnArtistThatJustJoinedAGigIsAConflictAndKeepsTheLineUp()
    {
        // Simulates a gig being logged between the "is it in use" check and the delete.
        var artist = await CreateArtistAsync("Band");
        var gig = await CreateGigAsync(await CreateVenueAsync("Hall"), [artist], new DateOnly(2024, 1, 1));
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GigLogDbContext>();
        db.Artists.Remove((await db.Artists.FindAsync(artist.Id))!);

        await Assert.ThrowsAsync<ConflictException>(() => ((IUnitOfWork)db).SaveChangesAsync(CancellationToken.None));

        var stored = await Client.GetFromJsonAsync<GigResponse>($"/api/gigs/{gig.Id}");
        Assert.Equal("Band", Assert.Single(stored!.Artists).Name);
    }

    [Fact]
    public async Task DeletingARecordThatAnotherRequestJustDeletedIsAConflict()
    {
        var artist = await CreateArtistAsync("Band");
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GigLogDbContext>();
        db.Artists.Remove((await db.Artists.FindAsync(artist.Id))!);
        await Client.DeleteAsync(new Uri($"/api/artists/{artist.Id}", UriKind.Relative));

        await Assert.ThrowsAsync<ConflictException>(() => ((IUnitOfWork)db).SaveChangesAsync(CancellationToken.None));
    }
}
