using GigLog.Application.Stats;

using Microsoft.EntityFrameworkCore;

namespace GigLog.Infrastructure.Persistence.Repositories;

internal sealed class StatsRepository(GigLogDbContext db) : IStatsRepository
{
    public async Task<IReadOnlyList<YearCount>> GigsPerYearAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Gigs
            .GroupBy(g => g.Date.Year)
            .Select(group => new { Year = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return rows.Select(r => new YearCount(r.Year, r.Count)).ToList();
    }

    public async Task<IReadOnlyList<ArtistCount>> MostSeenArtistsAsync(int top, CancellationToken cancellationToken)
    {
        var rows = await db.Artists
            .Select(a => new { a.Id, a.Name, Count = db.Gigs.Count(g => g.Artists.Any(x => x.Id == a.Id)) })
            .Where(r => r.Count > 0)
            .OrderByDescending(r => r.Count)
            .ThenBy(r => r.Name)
            .Take(top)
            .ToListAsync(cancellationToken);
        return rows.Select(r => new ArtistCount(r.Id, r.Name, r.Count)).ToList();
    }

    public async Task<IReadOnlyList<VenueRatingTotals>> VenueRatingTotalsAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Gigs
            .GroupBy(g => g.VenueId)
            .Select(group => new { VenueId = group.Key, Count = group.Count(), Sum = group.Sum(g => g.Rating) })
            .Join(db.Venues, r => r.VenueId, v => v.Id, (r, v) => new { r.VenueId, v.Name, v.City, r.Count, r.Sum })
            .ToListAsync(cancellationToken);
        return rows.Select(r => new VenueRatingTotals(r.VenueId, r.Name, r.City, r.Count, r.Sum)).ToList();
    }
}
