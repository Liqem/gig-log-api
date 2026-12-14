using FluentValidation;

using GigLog.Domain;

namespace GigLog.Application.Gigs;

public sealed class GigRequestValidator : AbstractValidator<GigRequest>
{
    public GigRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(r => r.VenueId).GreaterThan(0);
        RuleFor(r => r.ArtistIds).NotEmpty().WithMessage("A gig needs at least one artist.");
        RuleForEach(r => r.ArtistIds).GreaterThan(0);
        RuleFor(r => r.Date)
            .Must(date => date <= DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            .WithMessage("A gig can only be logged once it has happened, so the date cannot be in the future.");
        RuleFor(r => r.Rating).InclusiveBetween(Gig.MinRating, Gig.MaxRating);
        RuleFor(r => r.Notes).MaximumLength(Gig.MaxNotesLength);
    }
}
