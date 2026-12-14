using GigLog.Domain;

using Microsoft.EntityFrameworkCore;

namespace GigLog.Infrastructure.Persistence.Seeding;

/// <summary>A small, made up gig history so the API has something to show on first run.</summary>
public static class SampleData
{
    public static async Task<bool> SeedAsync(GigLogDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Artists.AnyAsync(cancellationToken) || await db.Venues.AnyAsync(cancellationToken))
        {
            return false;
        }

        var paperLanterns = new Artist("Paper Lanterns");
        var northernDrift = new Artist("Northern Drift");
        var theHollowPines = new Artist("The Hollow Pines");
        var amberStatic = new Artist("Amber Static");
        var keyOfSeas = new Artist("Key of Seas");

        var foundry = new Venue("The Foundry Rooms", "Sheffield");
        var cornExchange = new Venue("Old Corn Exchange", "Leeds");
        var harbourHall = new Venue("Harbour Hall", "Bristol");

        db.AddRange(
            new Gig(foundry, [paperLanterns, keyOfSeas], new DateOnly(2023, 3, 18), 4, "Packed out, great sound."),
            new Gig(cornExchange, [northernDrift], new DateOnly(2023, 9, 2), 5, "Best show of the year."),
            new Gig(harbourHall, [theHollowPines, amberStatic], new DateOnly(2023, 11, 24), 3, null),
            new Gig(foundry, [northernDrift, amberStatic], new DateOnly(2024, 2, 10), 4, "New songs sounded huge."),
            new Gig(cornExchange, [paperLanterns], new DateOnly(2024, 6, 21), 5, "Midsummer show, encore of three songs."),
            new Gig(harbourHall, [keyOfSeas], new DateOnly(2024, 10, 5), 2, "Sound problems all night."),
            new Gig(foundry, [northernDrift], new DateOnly(2025, 4, 12), 4, null),
            new Gig(cornExchange, [theHollowPines, paperLanterns], new DateOnly(2025, 8, 30), 5, "Double headline, both brilliant."));

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
