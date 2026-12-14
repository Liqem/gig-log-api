using GigLog.Application.Common;
using GigLog.Application.Gigs;
using GigLog.Domain;

using Microsoft.EntityFrameworkCore;

namespace GigLog.Infrastructure.Persistence.Repositories;

internal sealed class GigRepository(GigLogDbContext db) : IGigRepository
{
    public async Task<PagedResult<Gig>> ListAsync(GigQuery query, CancellationToken cancellationToken)
    {
        var gigs = db.Gigs.AsNoTracking();

        if (query.ArtistId is { } artistId)
        {
            gigs = gigs.Where(g => g.Artists.Any(a => a.Id == artistId));
        }

        if (query.VenueId is { } venueId)
        {
            gigs = gigs.Where(g => g.VenueId == venueId);
        }

        if (query.Year is { } year)
        {
            // A date range rather than Date.Year, so the index on date can be used.
            var from = new DateOnly(year, 1, 1);
            var to = from.AddYears(1);
            gigs = gigs.Where(g => g.Date >= from && g.Date < to);
        }

        var total = await gigs.CountAsync(cancellationToken);
        var page = await gigs
            .OrderByDescending(g => g.Date)
            .ThenByDescending(g => g.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Include(g => g.Venue)
            .Include(g => g.Artists)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return new PagedResult<Gig>(page, query.Page, query.PageSize, total);
    }

    public Task<Gig?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Gigs
            .Include(g => g.Venue)
            .Include(g => g.Artists)
            .SingleOrDefaultAsync(g => g.Id == id, cancellationToken);

    public void Add(Gig gig) => db.Gigs.Add(gig);

    public void Remove(Gig gig) => db.Gigs.Remove(gig);
}
