using System.Net;
using System.Net.Http.Json;

using GigLog.Application.Venues;

namespace GigLog.IntegrationTests;

public class VenueEndpointsTests(GigLogApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task CreateAndListVenues()
    {
        await CreateVenueAsync("The Leadmill", "Sheffield");
        await CreateVenueAsync("Brudenell Social Club", "Leeds");

        var venues = await Client.GetFromJsonAsync<List<VenueResponse>>("/api/venues");

        Assert.Equal(["Brudenell Social Club", "The Leadmill"], venues!.Select(v => v.Name));
    }

    [Fact]
    public async Task MissingFieldsAreReportedTogether()
    {
        var response = await Client.PostAsJsonAsync("/api/venues", new VenueRequest("", ""));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("name", problem.Errors.Keys);
        Assert.Contains("city", problem.Errors.Keys);
    }

    [Fact]
    public async Task TheSameNameAndCityIsAConflict()
    {
        await CreateVenueAsync("Hall", "York");

        var response = await Client.PostAsJsonAsync("/api/venues", new VenueRequest("HALL", "york"));

        await AssertProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UpdateChangesTheVenue()
    {
        var venue = await CreateVenueAsync("Hall", "York");

        var response = await Client.PutAsJsonAsync($"/api/venues/{venue.Id}", new VenueRequest("Hall Two", "Hull"));

        Assert.Equal(new VenueResponse(venue.Id, "Hall Two", "Hull"), await response.Content.ReadFromJsonAsync<VenueResponse>());
    }

    [Fact]
    public async Task AVenueWithGigsCannotBeDeletedButAnEmptyOneCan()
    {
        var used = await CreateVenueAsync("Used");
        var unused = await CreateVenueAsync("Unused");
        await CreateGigAsync(used, [await CreateArtistAsync("Band")], new DateOnly(2024, 1, 1));

        await AssertProblemAsync(await Client.DeleteAsync(new Uri($"/api/venues/{used.Id}", UriKind.Relative)), HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync(new Uri($"/api/venues/{unused.Id}", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task UpdatingAnUnknownVenueIsNotFound()
    {
        var response = await Client.PutAsJsonAsync("/api/venues/123", new VenueRequest("Hall", "York"));

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }
}
