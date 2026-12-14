using GigLog.Domain;

namespace GigLog.Application.Artists;

public interface IArtistRepository
{
    Task<IReadOnlyList<Artist>> ListAsync(CancellationToken cancellationToken);

    Task<Artist?> FindAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Artist>> FindManyAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    /// <summary>Case insensitive check, optionally ignoring the artist being updated.</summary>
    Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken cancellationToken);

    Task<bool> HasGigsAsync(int id, CancellationToken cancellationToken);

    void Add(Artist artist);

    void Remove(Artist artist);
}
