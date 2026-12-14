using GigLog.Application.Artists;
using GigLog.Domain;

using Microsoft.EntityFrameworkCore;

namespace GigLog.Infrastructure.Persistence.Repositories;

internal sealed class ArtistRepository(GigLogDbContext db) : IArtistRepository
{
    public async Task<IReadOnlyList<Artist>> ListAsync(CancellationToken cancellationToken) =>
        await db.Artists.AsNoTracking().OrderBy(a => a.Name).ToListAsync(cancellationToken);

    public Task<Artist?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Artists.SingleOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Artist>> FindManyAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        await db.Artists.Where(a => ids.Contains(a.Id)).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken cancellationToken)
    {
        var lowered = name.ToLowerInvariant();
        return db.Artists.AnyAsync(a => a.Id != exceptId && a.Name.ToLower() == lowered, cancellationToken);
    }

    public Task<bool> HasGigsAsync(int id, CancellationToken cancellationToken) =>
        db.Gigs.AnyAsync(g => g.Artists.Any(a => a.Id == id), cancellationToken);

    public void Add(Artist artist) => db.Artists.Add(artist);

    public void Remove(Artist artist) => db.Artists.Remove(artist);
}
