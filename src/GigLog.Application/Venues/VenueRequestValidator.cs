using FluentValidation;

using GigLog.Application.Common;
using GigLog.Domain;

namespace GigLog.Application.Venues;

public sealed class VenueRequestValidator : AbstractValidator<VenueRequest>
{
    public VenueRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Venue.MaxNameLength).WithoutNullCharacters();
        RuleFor(r => r.City).NotEmpty().MaximumLength(Venue.MaxCityLength).WithoutNullCharacters();
    }
}
