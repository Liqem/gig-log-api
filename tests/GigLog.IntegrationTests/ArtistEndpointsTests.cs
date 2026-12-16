using System.Net;
using System.Net.Http.Json;

using GigLog.Application.Artists;

namespace GigLog.IntegrationTests;

public class ArtistEndpointsTests(GigLogApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task CreateReturns201WithALocationThatCanBeFetched()
    {
        var response = await Client.PostAsJsonAsync("/api/artists", new ArtistRequest("  Wet Leg "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ArtistResponse>();
        Assert.Equal("Wet Leg", created!.Name);

        var fetched = await Client.GetFromJsonAsync<ArtistResponse>(response.Headers.Location);
        Assert.Equal(created, fetched);
    }

    [Fact]
    public async Task ABlankNameIsAValidationProblem()
    {
        var response = await Client.PostAsJsonAsync("/api/artists", new ArtistRequest(""));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("name", problem.Errors.Keys);
    }

    [Fact]
    public async Task ANameWithANullCharacterIsAValidationProblem()
    {
        var response = await Client.PostAsJsonAsync("/api/artists", new ArtistRequest("Ba\0nd"));

        var problem = await AssertValidationProblemAsync(response);
        Assert.Contains("name", problem.Errors.Keys);
    }

    [Fact]
    public async Task ADuplicateNameIgnoringCaseIsAConflict()
    {
        await CreateArtistAsync("Fontaines D.C.");

        var response = await Client.PostAsJsonAsync("/api/artists", new ArtistRequest("fontaines d.c."));

        await AssertProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task AnUnknownIdIsNotFound()
    {
        var response = await Client.GetAsync(new Uri("/api/artists/999", UriKind.Relative));

        var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Equal("Artist 999 was not found.", problem.Detail);
    }

    [Fact]
    public async Task ListIsOrderedByName()
    {
        await CreateArtistAsync("Zola");
        await CreateArtistAsync("Arlo");

        var artists = await Client.GetFromJsonAsync<List<ArtistResponse>>("/api/artists");

        Assert.Equal(["Arlo", "Zola"], artists!.Select(a => a.Name));
    }

    [Fact]
    public async Task UpdateRenamesTheArtist()
    {
        var artist = await CreateArtistAsync("Old Name");

        var response = await Client.PutAsJsonAsync($"/api/artists/{artist.Id}", new ArtistRequest("New Name"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await Client.GetFromJsonAsync<ArtistResponse>($"/api/artists/{artist.Id}");
        Assert.Equal("New Name", fetched!.Name);
    }

    [Fact]
    public async Task DeleteRemovesTheArtist()
    {
        var artist = await CreateArtistAsync("Short Lived");

        var response = await Client.DeleteAsync(new Uri($"/api/artists/{artist.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(new Uri($"/api/artists/{artist.Id}", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task AnArtistInAGigCannotBeDeleted()
    {
        var artist = await CreateArtistAsync("Headliner");
        var venue = await CreateVenueAsync("Hall");
        await CreateGigAsync(venue, [artist], new DateOnly(2024, 5, 1));

        var response = await Client.DeleteAsync(new Uri($"/api/artists/{artist.Id}", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.Conflict);
    }
}
