using FluentValidation;
using FluentValidation.Results;

namespace GigLog.Application.Stats;

public sealed class StatsService(IStatsRepository stats)
{
    public const int DefaultTop = 5;
    public const int MaxTop = 50;

    public async Task<StatsResponse> GetAsync(int top, CancellationToken cancellationToken)
    {
        if (top is < 1 or > MaxTop)
        {
            throw new ValidationException([new ValidationFailure("top", $"top must be between 1 and {MaxTop}.")]);
        }

        var perYear = (await stats.GigsPerYearAsync(cancellationToken)).OrderBy(y => y.Year).ToList();
        var mostSeen = await stats.MostSeenArtistsAsync(top, cancellationToken);
        var venueTotals = await stats.VenueRatingTotalsAsync(cancellationToken);

        return new StatsResponse(
            perYear.Sum(y => y.GigCount),
            perYear,
            mostSeen,
            AverageRatings(venueTotals));
    }

    /// <summary>Average rating per venue to 2 decimal places, best first, ties broken by gig count then name.</summary>
    internal static IReadOnlyList<VenueAverageRating> AverageRatings(IEnumerable<VenueRatingTotals> totals) =>
        totals
            .Where(t => t.GigCount > 0)
            .Select(t => new VenueAverageRating(
                t.VenueId,
                t.Name,
                t.City,
                t.GigCount,
                Math.Round((decimal)t.RatingSum / t.GigCount, 2, MidpointRounding.AwayFromZero)))
            .OrderByDescending(v => v.AverageRating)
            .ThenByDescending(v => v.GigCount)
            .ThenBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
