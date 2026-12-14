namespace GigLog.Domain;

/// <summary>A place where gigs happen.</summary>
public sealed class Venue
{
    public const int MaxNameLength = 200;
    public const int MaxCityLength = 100;

    public Venue(string name, string city)
    {
        Name = Guard.RequiredText(name, "Venue name", MaxNameLength);
        City = Guard.RequiredText(city, "City", MaxCityLength);
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public string City { get; private set; }

    public void Update(string name, string city)
    {
        Name = Guard.RequiredText(name, "Venue name", MaxNameLength);
        City = Guard.RequiredText(city, "City", MaxCityLength);
    }
}
