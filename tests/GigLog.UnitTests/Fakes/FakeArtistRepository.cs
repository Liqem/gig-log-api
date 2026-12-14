using GigLog.Application.Artists;
using GigLog.Domain;

namespace GigLog.UnitTests.Fakes;

internal sealed class FakeArtistRepository : IArtistRepository
{
    public List<Artist> Items { get; } = [];

    public HashSet<int> IdsWithGigs { get; } = [];

    public Artist Seed(string name) => Store(new Artist(name));

    public Task<IReadOnlyList<Artist>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Artist>>(Items.OrderBy(a => a.Name).ToList());

    public Task<Artist?> FindAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(a => a.Id == id));

    public Task<IReadOnlyList<Artist>> FindManyAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Artist>>(Items.Where(a => ids.Contains(a.Id)).ToList());

    public Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Any(a => a.Id != exceptId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> HasGigsAsync(int id, CancellationToken cancellationToken) => Task.FromResult(IdsWithGigs.Contains(id));

    public void Add(Artist artist) => Store(artist);

    public void Remove(Artist artist) => Items.Remove(artist);

    private Artist Store(Artist artist)
    {
        Items.Add(artist.WithId(Items.Count == 0 ? 1 : Items.Max(a => a.Id) + 1));
        return artist;
    }
}
