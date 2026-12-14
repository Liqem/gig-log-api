using GigLog.Domain;

namespace GigLog.Application.Venues;

public interface IVenueRepository
{
    Task<IReadOnlyList<Venue>> ListAsync(CancellationToken cancellationToken);

    Task<Venue?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>Case insensitive check on name and city, optionally ignoring the venue being updated.</summary>
    Task<bool> ExistsAsync(string name, string city, int? exceptId, CancellationToken cancellationToken);

    Task<bool> HasGigsAsync(int id, CancellationToken cancellationToken);

    void Add(Venue venue);

    void Remove(Venue venue);
}
