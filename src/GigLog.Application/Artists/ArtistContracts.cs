using GigLog.Domain;

namespace GigLog.Application.Artists;

public sealed record ArtistRequest(string Name);

public sealed record ArtistResponse(int Id, string Name)
{
    public static ArtistResponse From(Artist artist) => new(artist.Id, artist.Name);
}
