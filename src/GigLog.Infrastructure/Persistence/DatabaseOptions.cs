namespace GigLog.Infrastructure.Persistence;

/// <summary>Settings from the "Database" configuration section.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply pending EF Core migrations when the API starts.</summary>
    public bool MigrateOnStartup { get; set; } = true;

    /// <summary>Insert example artists, venues and gigs when the database is empty.</summary>
    public bool SeedSampleData { get; set; }
}
