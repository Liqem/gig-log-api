namespace GigLog.Domain;

/// <summary>A performer or band that has played at one or more gigs.</summary>
public sealed class Artist
{
    public const int MaxNameLength = 200;

    public Artist(string name)
    {
        Name = Guard.RequiredText(name, "Artist name", MaxNameLength);
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public void Rename(string name) => Name = Guard.RequiredText(name, "Artist name", MaxNameLength);
}
