using GigLog.Domain;

namespace GigLog.Application.Venues;

public sealed record VenueRequest(string Name, string City);

public sealed record VenueResponse(int Id, string Name, string City)
{
    public static VenueResponse From(Venue venue) => new(venue.Id, venue.Name, venue.City);
}
