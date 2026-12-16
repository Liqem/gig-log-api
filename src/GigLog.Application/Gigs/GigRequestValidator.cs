using FluentValidation;

using GigLog.Application.Common;
using GigLog.Domain;

namespace GigLog.Application.Gigs;

public sealed class GigRequestValidator : AbstractValidator<GigRequest>
{
    public GigRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(r => r.VenueId).GreaterThan(0);
        RuleFor(r => r.ArtistIds).NotEmpty().WithMessage("A gig needs at least one artist.");
        RuleFor(r => r.ArtistIds)
            .Must(ids => ids.Count <= GigRequest.MaxArtists)
            .When(r => r.ArtistIds is not null)
            .WithMessage($"A gig can have at most {GigRequest.MaxArtists} artists.");
        RuleForEach(r => r.ArtistIds).GreaterThan(0).When(r => r.ArtistIds?.Count <= GigRequest.MaxArtists);

        // A date left out of the JSON arrives as 0001-01-01, so the lower limit also catches a missing date.
        RuleFor(r => r.Date)
            .GreaterThanOrEqualTo(Gig.EarliestDate)
            .WithMessage($"A date is required, and cannot be before {Gig.EarliestDate:yyyy-MM-dd}.");
        RuleFor(r => r.Date)
            .Must(date => date <= DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            .WithMessage("A gig can only be logged once it has happened, so the date cannot be in the future.");
        RuleFor(r => r.Rating).InclusiveBetween(Gig.MinRating, Gig.MaxRating);
        RuleFor(r => r.Notes).MaximumLength(Gig.MaxNotesLength).WithoutNullCharacters();
    }
}
