using FluentValidation;

using GigLog.Application.Common;
using GigLog.Application.Gigs;
using GigLog.Domain;
using GigLog.UnitTests.Fakes;

namespace GigLog.UnitTests.Application;

public class GigServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    private readonly FakeGigRepository _gigs = new();
    private readonly FakeVenueRepository _venues = new();
    private readonly FakeArtistRepository _artists = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly GigService _service;
    private readonly Venue _venue;
    private readonly Artist _headliner;
    private readonly Artist _support;

    public GigServiceTests()
    {
        _service = new GigService(
            _gigs,
            _venues,
            _artists,
            _unitOfWork,
            new GigRequestValidator(new FixedTimeProvider(Now)),
            new GigQueryValidator());
        _venue = _venues.Seed("Hall", "Leeds");
        _headliner = _artists.Seed("Headliner");
        _support = _artists.Seed("Support");
    }

    private static CancellationToken Ct => CancellationToken.None;

    private GigRequest ValidRequest() => new(_venue.Id, [_headliner.Id, _support.Id], Today.AddDays(-10), 4, "Loud");

    [Fact]
    public async Task CreateLinksTheVenueAndArtists()
    {
        var gig = await _service.CreateAsync(ValidRequest(), Ct);

        Assert.Equal("Hall", gig.Venue.Name);
        Assert.Equal(["Headliner", "Support"], gig.Artists.Select(a => a.Name));
        Assert.Equal(4, gig.Rating);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task TodayIsAValidDate()
    {
        var gig = await _service.CreateAsync(ValidRequest() with { Date = Today }, Ct);

        Assert.Equal(Today, gig.Date);
    }

    [Fact]
    public async Task AFutureDateIsRejected()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(ValidRequest() with { Date = Today.AddDays(1) }, Ct));

        Assert.Contains(error.Errors, e => e.PropertyName == "Date");
    }

    [Fact]
    public async Task AMissingDateIsRejected()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(ValidRequest() with { Date = default }, Ct));

        Assert.Contains(error.Errors, e => e.PropertyName == "Date");
    }

    [Fact]
    public async Task NotesWithANullCharacterAreRejected()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(ValidRequest() with { Notes = "Lo\0ud" }, Ct));

        Assert.Contains(error.Errors, e => e.PropertyName == "Notes");
    }

    [Fact]
    public async Task TooManyArtistsGiveASingleError()
    {
        var ids = Enumerable.Repeat(-1, GigRequest.MaxArtists + 1).ToList();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(ValidRequest() with { ArtistIds = ids }, Ct));

        Assert.Equal("A gig can have at most 100 artists.", Assert.Single(error.Errors).ErrorMessage);
    }

    [Fact]
    public async Task AMissingLineUpIsRejected()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(ValidRequest() with { ArtistIds = null! }, Ct));

        Assert.Equal("A gig needs at least one artist.", Assert.Single(error.Errors).ErrorMessage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task ARatingOutsideOneToFiveIsRejected(int rating)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(ValidRequest() with { Rating = rating }, Ct));

        Assert.Contains(error.Errors, e => e.PropertyName == "Rating");
    }

    [Fact]
    public async Task AnEmptyLineUpIsRejected()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(ValidRequest() with { ArtistIds = [] }, Ct));

        Assert.Contains(error.Errors, e => e.ErrorMessage == "A gig needs at least one artist.");
    }

    [Fact]
    public async Task UnknownVenueAndArtistsAreReportedTogether()
    {
        var request = ValidRequest() with { VenueId = 99, ArtistIds = [_headliner.Id, 8, 7] };

        var error = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(request, Ct));

        Assert.Contains(error.Errors, e => e.PropertyName == "VenueId" && e.ErrorMessage == "Venue 99 does not exist.");
        Assert.Contains(error.Errors, e => e.PropertyName == "ArtistIds" && e.ErrorMessage == "These artists do not exist: 7, 8.");
        Assert.Empty(_gigs.Items);
    }

    [Fact]
    public async Task DuplicateArtistIdsAreTreatedAsOne()
    {
        var gig = await _service.CreateAsync(ValidRequest() with { ArtistIds = [_headliner.Id, _headliner.Id] }, Ct);

        Assert.Single(gig.Artists);
    }

    [Fact]
    public async Task UpdateReplacesTheDetails()
    {
        var created = await _service.CreateAsync(ValidRequest(), Ct);
        var otherVenue = _venues.Seed("Club", "Hull");

        var updated = await _service.UpdateAsync(
            created.Id,
            new GigRequest(otherVenue.Id, [_support.Id], Today.AddDays(-1), 2, null),
            Ct);

        Assert.Equal("Club", updated.Venue.Name);
        Assert.Equal(["Support"], updated.Artists.Select(a => a.Name));
        Assert.Equal(2, updated.Rating);
        Assert.Null(updated.Notes);
    }

    [Fact]
    public async Task UpdateAndDeleteOfAnUnknownGigAreNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(5, ValidRequest(), Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(5, Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(5, Ct));
    }

    [Fact]
    public async Task DeleteRemovesTheGig()
    {
        var created = await _service.CreateAsync(ValidRequest(), Ct);

        await _service.DeleteAsync(created.Id, Ct);

        Assert.Empty(_gigs.Items);
    }

    [Fact]
    public async Task ListReturnsPagingMetadata()
    {
        for (var i = 0; i < 5; i++)
        {
            await _service.CreateAsync(ValidRequest() with { Date = Today.AddDays(-i) }, Ct);
        }

        var page = await _service.ListAsync(new GigQuery(Page: 2, PageSize: 2), Ct);

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.Equal(Today.AddDays(-2), page.Items[0].Date);
    }

    [Theory]
    [InlineData(0, 20, null, "Page")]
    [InlineData(int.MaxValue, 100, null, "Page")]
    [InlineData(1, 0, null, "PageSize")]
    [InlineData(1, 101, null, "PageSize")]
    [InlineData(1, 20, 1800, "Year")]
    public async Task ListRejectsAnInvalidQuery(int page, int pageSize, int? year, string property)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => _service.ListAsync(new GigQuery(Year: year, Page: page, PageSize: pageSize), Ct));

        Assert.Contains(error.Errors, e => e.PropertyName == property);
    }

    [Fact]
    public void AnEmptyPageHasZeroPages()
    {
        var page = new PagedResult<int>([], 1, 20, 0);

        Assert.Equal(0, page.TotalPages);
    }
}
