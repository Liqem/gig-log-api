using FluentValidation;
using FluentValidation.Results;

using GigLog.Application.Artists;
using GigLog.Application.Common;
using GigLog.Application.Venues;
using GigLog.Domain;

namespace GigLog.Application.Gigs;

public sealed class GigService(
    IGigRepository gigs,
    IVenueRepository venues,
    IArtistRepository artists,
    IUnitOfWork unitOfWork,
    IValidator<GigRequest> requestValidator,
    IValidator<GigQuery> queryValidator)
{
    public async Task<PagedResult<GigResponse>> ListAsync(GigQuery query, CancellationToken cancellationToken)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var page = await gigs.ListAsync(query, cancellationToken);
        return page.Map(GigResponse.From);
    }

    public async Task<GigResponse> GetAsync(int id, CancellationToken cancellationToken) =>
        GigResponse.From(await FindOrThrowAsync(id, cancellationToken));

    public async Task<GigResponse> CreateAsync(GigRequest request, CancellationToken cancellationToken)
    {
        var (venue, lineUp) = await ResolveAsync(request, cancellationToken);

        var gig = new Gig(venue, lineUp, request.Date, request.Rating, request.Notes);
        gigs.Add(gig);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return GigResponse.From(gig);
    }

    public async Task<GigResponse> UpdateAsync(int id, GigRequest request, CancellationToken cancellationToken)
    {
        var gig = await FindOrThrowAsync(id, cancellationToken);
        var (venue, lineUp) = await ResolveAsync(request, cancellationToken);

        gig.Update(venue, lineUp, request.Date, request.Rating, request.Notes);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return GigResponse.From(gig);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var gig = await FindOrThrowAsync(id, cancellationToken);
        gigs.Remove(gig);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Gig> FindOrThrowAsync(int id, CancellationToken cancellationToken) =>
        await gigs.FindAsync(id, cancellationToken) ?? throw NotFoundException.For("Gig", id);

    /// <summary>Validates the request and loads the venue and artists it refers to.</summary>
    private async Task<(Venue Venue, IReadOnlyList<Artist> LineUp)> ResolveAsync(
        GigRequest request,
        CancellationToken cancellationToken)
    {
        await requestValidator.ValidateAndThrowAsync(request, cancellationToken);

        var failures = new List<ValidationFailure>();
        var venue = await venues.FindAsync(request.VenueId, cancellationToken);
        if (venue is null)
        {
            failures.Add(new ValidationFailure(nameof(GigRequest.VenueId), $"Venue {request.VenueId} does not exist."));
        }

        var ids = request.ArtistIds.Distinct().ToList();
        var lineUp = await artists.FindManyAsync(ids, cancellationToken);
        var missing = ids.Except(lineUp.Select(a => a.Id)).Order().ToList();
        if (missing.Count > 0)
        {
            failures.Add(new ValidationFailure(
                nameof(GigRequest.ArtistIds),
                $"These artists do not exist: {string.Join(", ", missing)}."));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        return (venue!, lineUp);
    }
}
