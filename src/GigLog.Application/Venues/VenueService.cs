using FluentValidation;

using GigLog.Application.Common;
using GigLog.Domain;

namespace GigLog.Application.Venues;

public sealed class VenueService(
    IVenueRepository venues,
    IUnitOfWork unitOfWork,
    IValidator<VenueRequest> validator)
{
    public async Task<IReadOnlyList<VenueResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await venues.ListAsync(cancellationToken);
        return all.Select(VenueResponse.From).ToList();
    }

    public async Task<VenueResponse> GetAsync(int id, CancellationToken cancellationToken) =>
        VenueResponse.From(await FindOrThrowAsync(id, cancellationToken));

    public async Task<VenueResponse> CreateAsync(VenueRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureIsNewAsync(request, exceptId: null, cancellationToken);

        var venue = new Venue(request.Name, request.City);
        venues.Add(venue);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return VenueResponse.From(venue);
    }

    public async Task<VenueResponse> UpdateAsync(int id, VenueRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var venue = await FindOrThrowAsync(id, cancellationToken);
        await EnsureIsNewAsync(request, exceptId: id, cancellationToken);

        venue.Update(request.Name, request.City);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return VenueResponse.From(venue);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var venue = await FindOrThrowAsync(id, cancellationToken);
        if (await venues.HasGigsAsync(id, cancellationToken))
        {
            throw new ConflictException($"Venue {id} has gigs logged against it. Delete or move those gigs first.");
        }

        venues.Remove(venue);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Venue> FindOrThrowAsync(int id, CancellationToken cancellationToken) =>
        await venues.FindAsync(id, cancellationToken) ?? throw NotFoundException.For("Venue", id);

    private async Task EnsureIsNewAsync(VenueRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var city = request.City.Trim();
        if (await venues.ExistsAsync(name, city, exceptId, cancellationToken))
        {
            throw new ConflictException($"A venue called '{name}' in {city} already exists.");
        }
    }
}
