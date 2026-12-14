using GigLog.Domain;

namespace GigLog.UnitTests.Domain;

public class VenueTests
{
    [Fact]
    public void TrimsNameAndCity()
    {
        var venue = new Venue(" The Leadmill ", " Sheffield ");

        Assert.Equal("The Leadmill", venue.Name);
        Assert.Equal("Sheffield", venue.City);
    }

    [Fact]
    public void RequiresACity()
    {
        var error = Assert.Throws<DomainException>(() => new Venue("The Leadmill", ""));

        Assert.Equal("City is required.", error.Message);
    }

    [Fact]
    public void RejectsACityThatIsTooLong()
    {
        Assert.Throws<DomainException>(() => new Venue("Hall", new string('c', Venue.MaxCityLength + 1)));
    }

    [Fact]
    public void UpdateChangesBothFields()
    {
        var venue = new Venue("Old", "Leeds");

        venue.Update("New", "York");

        Assert.Equal("New", venue.Name);
        Assert.Equal("York", venue.City);
    }
}
