using GigLog.Application.Common;
using GigLog.Domain;

namespace GigLog.Application.Gigs;

public interface IGigRepository
{
    /// <summary>Gigs matching the query, newest first, with their venue and artists loaded.</summary>
    Task<PagedResult<Gig>> ListAsync(GigQuery query, CancellationToken cancellationToken);

    Task<Gig?> FindAsync(int id, CancellationToken cancellationToken);

    void Add(Gig gig);

    void Remove(Gig gig);
}
