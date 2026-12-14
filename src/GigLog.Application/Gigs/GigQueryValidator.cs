using FluentValidation;

namespace GigLog.Application.Gigs;

public sealed class GigQueryValidator : AbstractValidator<GigQuery>
{
    public GigQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, GigQuery.MaxPageSize);
        RuleFor(q => q.Year).InclusiveBetween(1900, 2100).When(q => q.Year is not null);
        RuleFor(q => q.ArtistId).GreaterThan(0).When(q => q.ArtistId is not null);
        RuleFor(q => q.VenueId).GreaterThan(0).When(q => q.VenueId is not null);
    }
}
