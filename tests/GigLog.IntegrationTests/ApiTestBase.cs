using System.Net;
using System.Net.Http.Json;

using GigLog.Application.Artists;
using GigLog.Application.Gigs;
using GigLog.Application.Venues;

using Microsoft.AspNetCore.Http;

namespace GigLog.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public abstract class ApiTestBase(GigLogApiFactory factory) : IAsyncLifetime
{
    protected GigLogApiFactory Factory { get; } = factory;

    protected HttpClient Client { get; } = factory.CreateClient();

    public Task InitializeAsync() => Factory.ResetDatabaseAsync();

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }

    protected async Task<ArtistResponse> CreateArtistAsync(string name)
    {
        var response = await Client.PostAsJsonAsync("/api/artists", new ArtistRequest(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ArtistResponse>())!;
    }

    protected async Task<VenueResponse> CreateVenueAsync(string name, string city = "Leeds")
    {
        var response = await Client.PostAsJsonAsync("/api/venues", new VenueRequest(name, city));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<VenueResponse>())!;
    }

    protected async Task<GigResponse> CreateGigAsync(VenueResponse venue, IEnumerable<ArtistResponse> artists, DateOnly date, int rating = 4)
    {
        var request = new GigRequest(venue.Id, artists.Select(a => a.Id).ToList(), date, rating, null);
        var response = await Client.PostAsJsonAsync("/api/gigs", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GigResponse>())!;
    }

    protected static async Task<HttpValidationProblemDetails> AssertValidationProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>())!;
    }

    protected static async Task<Microsoft.AspNetCore.Mvc.ProblemDetails> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = (await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>())!;
        Assert.Equal((int)status, problem.Status);
        return problem;
    }
}
