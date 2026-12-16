namespace GigLog.Domain;

/// <summary>One concert: a venue, the artists who played, the date, and how good it was.</summary>
public sealed class Gig
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int MaxNotesLength = 2000;

    /// <summary>Anything earlier is a typing mistake or a missing value, not a gig someone attended.</summary>
    public static readonly DateOnly EarliestDate = new(1900, 1, 1);

    private readonly List<Artist> _artists = [];

    public Gig(Venue venue, IEnumerable<Artist> artists, DateOnly date, int rating, string? notes)
    {
        Update(venue, artists, date, rating, notes);
    }

    // Used by Entity Framework Core when loading from the database.
    private Gig()
    {
    }

    public int Id { get; private set; }

    public DateOnly Date { get; private set; }

    public int Rating { get; private set; }

    public string? Notes { get; private set; }

    public int VenueId { get; private set; }

    public Venue Venue { get; private set; } = null!;

    public IReadOnlyCollection<Artist> Artists => _artists.AsReadOnly();

    public void Update(Venue venue, IEnumerable<Artist> artists, DateOnly date, int rating, string? notes)
    {
        ArgumentNullException.ThrowIfNull(venue);
        ArgumentNullException.ThrowIfNull(artists);

        var distinctArtists = artists.Distinct().ToList();
        if (distinctArtists.Count == 0)
        {
            throw new DomainException("A gig needs at least one artist.");
        }

        if (date < EarliestDate)
        {
            throw new DomainException($"Date cannot be before {EarliestDate:yyyy-MM-dd}.");
        }

        if (rating is < MinRating or > MaxRating)
        {
            throw new DomainException($"Rating must be between {MinRating} and {MaxRating}.");
        }

        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (trimmedNotes?.Length > MaxNotesLength)
        {
            throw new DomainException($"Notes must be {MaxNotesLength} characters or fewer.");
        }

        Venue = venue;
        VenueId = venue.Id;
        Date = date;
        Rating = rating;
        Notes = trimmedNotes;
        _artists.Clear();
        _artists.AddRange(distinctArtists);
    }
}
