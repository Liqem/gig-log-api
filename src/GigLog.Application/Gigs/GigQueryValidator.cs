using FluentValidation;

using GigLog.Domain;

namespace GigLog.Application.Gigs;

public sealed class GigQueryValidator : AbstractValidator<GigQuery>
{
    public GigQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.Page)
            .Must((query, page) => (page - 1L) * query.PageSize <= int.MaxValue)
            .WithMessage("'Page' is too large."); // the row offset has to fit in an int
        RuleFor(q => q.PageSize).InclusiveBetween(1, GigQuery.MaxPageSize);
        RuleFor(q => q.Year).InclusiveBetween(Gig.EarliestDate.Year, 2100).When(q => q.Year is not null);
        RuleFor(q => q.ArtistId).GreaterThan(0).When(q => q.ArtistId is not null);
        RuleFor(q => q.VenueId).GreaterThan(0).When(q => q.VenueId is not null);
    }
}
