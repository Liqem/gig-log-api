using FluentValidation;

using GigLog.Application.Common;
using GigLog.Domain;

namespace GigLog.Application.Artists;

public sealed class ArtistService(
    IArtistRepository artists,
    IUnitOfWork unitOfWork,
    IValidator<ArtistRequest> validator)
{
    public async Task<IReadOnlyList<ArtistResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await artists.ListAsync(cancellationToken);
        return all.Select(ArtistResponse.From).ToList();
    }

    public async Task<ArtistResponse> GetAsync(int id, CancellationToken cancellationToken) =>
        ArtistResponse.From(await FindOrThrowAsync(id, cancellationToken));

    public async Task<ArtistResponse> CreateAsync(ArtistRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureNameIsFreeAsync(request.Name, exceptId: null, cancellationToken);

        var artist = new Artist(request.Name);
        artists.Add(artist);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ArtistResponse.From(artist);
    }

    public async Task<ArtistResponse> UpdateAsync(int id, ArtistRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var artist = await FindOrThrowAsync(id, cancellationToken);
        await EnsureNameIsFreeAsync(request.Name, exceptId: id, cancellationToken);

        artist.Rename(request.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ArtistResponse.From(artist);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var artist = await FindOrThrowAsync(id, cancellationToken);
        if (await artists.HasGigsAsync(id, cancellationToken))
        {
            throw new ConflictException($"Artist {id} appears in one or more gigs. Remove it from those gigs first.");
        }

        artists.Remove(artist);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Artist> FindOrThrowAsync(int id, CancellationToken cancellationToken) =>
        await artists.FindAsync(id, cancellationToken) ?? throw NotFoundException.For("Artist", id);

    private async Task EnsureNameIsFreeAsync(string name, int? exceptId, CancellationToken cancellationToken)
    {
        if (await artists.NameExistsAsync(name.Trim(), exceptId, cancellationToken))
        {
            throw new ConflictException($"An artist called '{name.Trim()}' already exists.");
        }
    }
}
