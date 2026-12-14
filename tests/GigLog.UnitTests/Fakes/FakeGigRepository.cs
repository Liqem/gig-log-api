using GigLog.Application.Common;
using GigLog.Application.Gigs;
using GigLog.Domain;

namespace GigLog.UnitTests.Fakes;

internal sealed class FakeGigRepository : IGigRepository
{
    public List<Gig> Items { get; } = [];

    public Task<PagedResult<Gig>> ListAsync(GigQuery query, CancellationToken cancellationToken)
    {
        var matches = Items
            .Where(g => query.ArtistId is null || g.Artists.Any(a => a.Id == query.ArtistId))
            .Where(g => query.VenueId is null || g.VenueId == query.VenueId)
            .Where(g => query.Year is null || g.Date.Year == query.Year)
            .OrderByDescending(g => g.Date)
            .ToList();
        var page = matches.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<Gig>(page, query.Page, query.PageSize, matches.Count));
    }

    public Task<Gig?> FindAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(g => g.Id == id));

    public void Add(Gig gig) => Items.Add(gig.WithId(Items.Count == 0 ? 1 : Items.Max(g => g.Id) + 1));

    public void Remove(Gig gig) => Items.Remove(gig);
}
