using GigLog.Application.Artists;

namespace GigLog.Api.Endpoints;

internal static class ArtistEndpoints
{
    public static IEndpointRouteBuilder MapArtistEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/artists").WithTags("Artists");

        group.MapGet("/", async (ArtistService service, CancellationToken ct) =>
                TypedResults.Ok(await service.ListAsync(ct)))
            .WithName("ListArtists")
            .WithSummary("List all artists, ordered by name.");

        group.MapGet("/{id:int}", async (int id, ArtistService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetAsync(id, ct)))
            .WithName("GetArtist")
            .WithSummary("Get one artist.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (ArtistRequest request, ArtistService service, CancellationToken ct) =>
            {
                var created = await service.CreateAsync(request, ct);
                return TypedResults.CreatedAtRoute(created, "GetArtist", new { id = created.Id });
            })
            .WithName("CreateArtist")
            .WithSummary("Add an artist. Names must be unique, ignoring case.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:int}", async (int id, ArtistRequest request, ArtistService service, CancellationToken ct) =>
                TypedResults.Ok(await service.UpdateAsync(id, request, ct)))
            .WithName("UpdateArtist")
            .WithSummary("Rename an artist.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", async (int id, ArtistService service, CancellationToken ct) =>
            {
                await service.DeleteAsync(id, ct);
                return TypedResults.NoContent();
            })
            .WithName("DeleteArtist")
            .WithSummary("Delete an artist that is not part of any gig.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
