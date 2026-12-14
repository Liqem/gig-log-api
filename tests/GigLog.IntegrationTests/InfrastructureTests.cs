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
        db.Artists.Add(new Artist("Twin"));

        await Assert.ThrowsAsync<ConflictException>(() => ((IUnitOfWork)db).SaveChangesAsync(CancellationToken.None));
    }
}
