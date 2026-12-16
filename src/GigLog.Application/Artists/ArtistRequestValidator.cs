using FluentValidation;

using GigLog.Application.Common;
using GigLog.Domain;

namespace GigLog.Application.Artists;

public sealed class ArtistRequestValidator : AbstractValidator<ArtistRequest>
{
    public ArtistRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Artist.MaxNameLength).WithoutNullCharacters();
    }
}
