using GigLog.Application.Venues;
using GigLog.Domain;

using Microsoft.EntityFrameworkCore;

namespace GigLog.Infrastructure.Persistence.Repositories;

internal sealed class VenueRepository(GigLogDbContext db) : IVenueRepository
{
    public async Task<IReadOnlyList<Venue>> ListAsync(CancellationToken cancellationToken) =>
        await db.Venues.AsNoTracking().OrderBy(v => v.Name).ThenBy(v => v.City).ToListAsync(cancellationToken);

    public Task<Venue?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Venues.SingleOrDefaultAsync(v => v.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(string name, string city, int? exceptId, CancellationToken cancellationToken)
    {
        var loweredName = name.ToLowerInvariant();
        var loweredCity = city.ToLowerInvariant();
        return db.Venues.AnyAsync(
            v => v.Id != exceptId && v.Name.ToLower() == loweredName && v.City.ToLower() == loweredCity,
            cancellationToken);
    }

    public Task<bool> HasGigsAsync(int id, CancellationToken cancellationToken) =>
        db.Gigs.AnyAsync(g => g.VenueId == id, cancellationToken);

    public void Add(Venue venue) => db.Venues.Add(venue);

    public void Remove(Venue venue) => db.Venues.Remove(venue);
}
