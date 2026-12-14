using FluentValidation;

using GigLog.Domain;

namespace GigLog.Application.Venues;

public sealed class VenueRequestValidator : AbstractValidator<VenueRequest>
{
    public VenueRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Venue.MaxNameLength);
        RuleFor(r => r.City).NotEmpty().MaximumLength(Venue.MaxCityLength);
    }
}
