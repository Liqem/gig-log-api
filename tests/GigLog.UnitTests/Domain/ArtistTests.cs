using GigLog.Domain;

namespace GigLog.UnitTests.Domain;

public class ArtistTests
{
    [Fact]
    public void TrimsTheName()
    {
        var artist = new Artist("  Radiohead  ");

        Assert.Equal("Radiohead", artist.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsABlankName(string name)
    {
        var error = Assert.Throws<DomainException>(() => new Artist(name));

        Assert.Equal("Artist name is required.", error.Message);
    }

    [Fact]
    public void RejectsANameThatIsTooLong()
    {
        Assert.Throws<DomainException>(() => new Artist(new string('a', Artist.MaxNameLength + 1)));
    }

    [Fact]
    public void RenameAppliesTheSameRules()
    {
        var artist = new Artist("Old name");

        artist.Rename(" New name ");

        Assert.Equal("New name", artist.Name);
        Assert.Throws<DomainException>(() => artist.Rename(" "));
    }
}
