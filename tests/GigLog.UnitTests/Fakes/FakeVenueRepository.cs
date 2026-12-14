using GigLog.Application.Venues;
using GigLog.Domain;

namespace GigLog.UnitTests.Fakes;

internal sealed class FakeVenueRepository : IVenueRepository
{
    public List<Venue> Items { get; } = [];

    public HashSet<int> IdsWithGigs { get; } = [];

    public Venue Seed(string name, string city) => Store(new Venue(name, city));

    public Task<IReadOnlyList<Venue>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Venue>>(Items.OrderBy(v => v.Name).ToList());

    public Task<Venue?> FindAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(v => v.Id == id));

    public Task<bool> ExistsAsync(string name, string city, int? exceptId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Any(v =>
            v.Id != exceptId
            && string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase)
            && string.Equals(v.City, city, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> HasGigsAsync(int id, CancellationToken cancellationToken) => Task.FromResult(IdsWithGigs.Contains(id));

    public void Add(Venue venue) => Store(venue);

    public void Remove(Venue venue) => Items.Remove(venue);

    private Venue Store(Venue venue)
    {
        Items.Add(venue.WithId(Items.Count == 0 ? 1 : Items.Max(v => v.Id) + 1));
        return venue;
    }
}
