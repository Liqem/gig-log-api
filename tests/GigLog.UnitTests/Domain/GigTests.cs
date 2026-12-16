using GigLog.Domain;

namespace GigLog.UnitTests.Domain;

public class GigTests
{
    private static readonly Venue Venue = new("Hall", "Leeds");
    private static readonly Artist Headliner = new("Headliner");
    private static readonly Artist Support = new("Support");
    private static readonly DateOnly Date = new(2024, 5, 17);

    [Fact]
    public void CreatesAGigWithItsArtists()
    {
        var gig = new Gig(Venue, [Headliner, Support], Date, 4, "Great night");

        Assert.Same(Venue, gig.Venue);
        Assert.Equal([Headliner, Support], gig.Artists);
        Assert.Equal(Date, gig.Date);
        Assert.Equal(4, gig.Rating);
        Assert.Equal("Great night", gig.Notes);
    }

    [Fact]
    public void IgnoresTheSameArtistListedTwice()
    {
        var gig = new Gig(Venue, [Headliner, Headliner], Date, 4, null);

        Assert.Single(gig.Artists);
    }

    [Fact]
    public void NeedsAtLeastOneArtist()
    {
        var error = Assert.Throws<DomainException>(() => new Gig(Venue, [], Date, 3, null));

        Assert.Equal("A gig needs at least one artist.", error.Message);
    }

    [Fact]
    public void RejectsADateBeforeTheEarliestAllowed()
    {
        Assert.Throws<DomainException>(() => new Gig(Venue, [Headliner], Gig.EarliestDate.AddDays(-1), 3, null));
        Assert.Equal(Gig.EarliestDate, new Gig(Venue, [Headliner], Gig.EarliestDate, 3, null).Date);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void RejectsARatingOutsideOneToFive(int rating)
    {
        Assert.Throws<DomainException>(() => new Gig(Venue, [Headliner], Date, rating, null));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void AcceptsTheRatingBoundaries(int rating)
    {
        var gig = new Gig(Venue, [Headliner], Date, rating, null);

        Assert.Equal(rating, gig.Rating);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void StoresBlankNotesAsNull(string? notes)
    {
        var gig = new Gig(Venue, [Headliner], Date, 3, notes);

        Assert.Null(gig.Notes);
    }

    [Fact]
    public void RejectsNotesThatAreTooLong()
    {
        var notes = new string('n', Gig.MaxNotesLength + 1);

        Assert.Throws<DomainException>(() => new Gig(Venue, [Headliner], Date, 3, notes));
    }

    [Fact]
    public void UpdateReplacesTheArtistList()
    {
        var gig = new Gig(Venue, [Headliner, Support], Date, 3, null);
        var otherVenue = new Venue("Club", "Hull");

        gig.Update(otherVenue, [Support], Date.AddDays(1), 5, "Moved");

        Assert.Same(otherVenue, gig.Venue);
        Assert.Equal([Support], gig.Artists);
        Assert.Equal(5, gig.Rating);
    }

    [Fact]
    public void AFailedUpdateLeavesTheGigUnchanged()
    {
        var gig = new Gig(Venue, [Headliner], Date, 3, "Original");

        Assert.Throws<DomainException>(() => gig.Update(Venue, [Support], Date, 9, "Changed"));

        Assert.Equal([Headliner], gig.Artists);
        Assert.Equal("Original", gig.Notes);
    }
}
