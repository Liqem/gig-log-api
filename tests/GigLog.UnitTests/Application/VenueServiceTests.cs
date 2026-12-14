using FluentValidation;

using GigLog.Application.Common;
using GigLog.Application.Venues;
using GigLog.UnitTests.Fakes;

namespace GigLog.UnitTests.Application;

public class VenueServiceTests
{
    private readonly FakeVenueRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly VenueService _service;

    public VenueServiceTests()
    {
        _service = new VenueService(_repository, _unitOfWork, new VenueRequestValidator());
    }

    private static CancellationToken Ct => CancellationToken.None;

    [Fact]
    public async Task CreateSavesTheVenue()
    {
        var created = await _service.CreateAsync(new VenueRequest("Brudenell Social Club", "Leeds"), Ct);

        Assert.Equal(new VenueResponse(1, "Brudenell Social Club", "Leeds"), created);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateReportsEveryInvalidField()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(new VenueRequest("", ""), Ct));

        Assert.Equal(["City", "Name"], error.Errors.Select(e => e.PropertyName).Distinct().Order());
    }

    [Fact]
    public async Task TheSameNameInADifferentCityIsAllowed()
    {
        _repository.Seed("The Academy", "Leeds");

        var created = await _service.CreateAsync(new VenueRequest("The Academy", "Bristol"), Ct);

        Assert.Equal("Bristol", created.City);
    }

    [Fact]
    public async Task TheSameNameAndCityIsAConflict()
    {
        _repository.Seed("The Academy", "Leeds");

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(new VenueRequest("the academy", "LEEDS"), Ct));
    }

    [Fact]
    public async Task ListAndGetReturnStoredVenues()
    {
        var venue = _repository.Seed("Hall", "Hull");

        Assert.Single(await _service.ListAsync(Ct));
        Assert.Equal("Hall", (await _service.GetAsync(venue.Id, Ct)).Name);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(99, Ct));
    }

    [Fact]
    public async Task UpdateChangesNameAndCity()
    {
        var venue = _repository.Seed("Old", "York");

        var updated = await _service.UpdateAsync(venue.Id, new VenueRequest("New", "Hull"), Ct);

        Assert.Equal(new VenueResponse(venue.Id, "New", "Hull"), updated);
    }

    [Fact]
    public async Task DeleteRefusesAVenueWithGigs()
    {
        var venue = _repository.Seed("Busy", "York");
        _repository.IdsWithGigs.Add(venue.Id);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(venue.Id, Ct));
    }

    [Fact]
    public async Task DeleteRemovesAVenueWithoutGigs()
    {
        var venue = _repository.Seed("Quiet", "York");

        await _service.DeleteAsync(venue.Id, Ct);

        Assert.Empty(_repository.Items);
    }
}
