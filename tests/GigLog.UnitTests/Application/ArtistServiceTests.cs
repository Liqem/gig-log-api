using FluentValidation;

using GigLog.Application.Artists;
using GigLog.Application.Common;
using GigLog.UnitTests.Fakes;

namespace GigLog.UnitTests.Application;

public class ArtistServiceTests
{
    private readonly FakeArtistRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ArtistService _service;

    public ArtistServiceTests()
    {
        _service = new ArtistService(_repository, _unitOfWork, new ArtistRequestValidator());
    }

    private static CancellationToken Ct => CancellationToken.None;

    [Fact]
    public async Task CreateSavesTheArtistAndReturnsIt()
    {
        var created = await _service.CreateAsync(new ArtistRequest(" Wet Leg "), Ct);

        Assert.Equal("Wet Leg", created.Name);
        Assert.Single(_repository.Items);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateRejectsAnInvalidRequestBeforeTouchingTheRepository()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(new ArtistRequest(""), Ct));

        Assert.Contains(error.Errors, e => e.PropertyName == "Name");
        Assert.Empty(_repository.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateRejectsADuplicateNameIgnoringCase()
    {
        _repository.Seed("Wet Leg");

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(new ArtistRequest("wet leg"), Ct));
    }

    [Fact]
    public async Task GetThrowsNotFoundForAnUnknownId()
    {
        var error = await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(42, Ct));

        Assert.Equal("Artist 42 was not found.", error.Message);
    }

    [Fact]
    public async Task ListReturnsArtistsInNameOrder()
    {
        _repository.Seed("Zola");
        _repository.Seed("Arlo");

        var list = await _service.ListAsync(Ct);

        Assert.Equal(["Arlo", "Zola"], list.Select(a => a.Name));
    }

    [Fact]
    public async Task UpdateRenamesTheArtist()
    {
        var artist = _repository.Seed("Old");

        var updated = await _service.UpdateAsync(artist.Id, new ArtistRequest("New"), Ct);

        Assert.Equal("New", updated.Name);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateAllowsKeepingTheSameName()
    {
        var artist = _repository.Seed("Same");

        var updated = await _service.UpdateAsync(artist.Id, new ArtistRequest("SAME"), Ct);

        Assert.Equal("SAME", updated.Name);
    }

    [Fact]
    public async Task UpdateRejectsTakingAnotherArtistsName()
    {
        _repository.Seed("Taken");
        var artist = _repository.Seed("Mine");

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(artist.Id, new ArtistRequest("Taken"), Ct));
    }

    [Fact]
    public async Task DeleteRemovesAnArtistWithNoGigs()
    {
        var artist = _repository.Seed("Gone");

        await _service.DeleteAsync(artist.Id, Ct);

        Assert.Empty(_repository.Items);
    }

    [Fact]
    public async Task DeleteRefusesAnArtistThatAppearsInAGig()
    {
        var artist = _repository.Seed("Busy");
        _repository.IdsWithGigs.Add(artist.Id);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(artist.Id, Ct));
        Assert.Single(_repository.Items);
    }
}
