using GigLog.Application.Gigs;

namespace GigLog.Api.Endpoints;

internal static class GigEndpoints
{
    public static IEndpointRouteBuilder MapGigEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/gigs").WithTags("Gigs");

        group.MapGet("/", async (
                int? artistId,
                int? venueId,
                int? year,
                int? page,
                int? pageSize,
                GigService service,
                CancellationToken ct) =>
            {
                var query = new GigQuery(artistId, venueId, year, page ?? 1, pageSize ?? 20);
                return TypedResults.Ok(await service.ListAsync(query, ct));
            })
            .WithName("ListGigs")
            .WithSummary("List gigs, newest first. Filter by artist, venue or year; page with page and pageSize (max 100).")
            .ProducesValidationProblem();

        group.MapGet("/{id:int}", async (int id, GigService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetAsync(id, ct)))
            .WithName("GetGig")
            .WithSummary("Get one gig with its venue and artists.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (GigRequest request, GigService service, CancellationToken ct) =>
            {
                var created = await service.CreateAsync(request, ct);
                return TypedResults.CreatedAtRoute(created, "GetGig", new { id = created.Id });
            })
            .WithName("CreateGig")
            .WithSummary("Log a gig: one venue, one or more artists, a past date and a rating from 1 to 5.")
            .ProducesValidationProblem();

        group.MapPut("/{id:int}", async (int id, GigRequest request, GigService service, CancellationToken ct) =>
                TypedResults.Ok(await service.UpdateAsync(id, request, ct)))
            .WithName("UpdateGig")
            .WithSummary("Replace a gig's details.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:int}", async (int id, GigService service, CancellationToken ct) =>
            {
                await service.DeleteAsync(id, ct);
                return TypedResults.NoContent();
            })
            .WithName("DeleteGig")
            .WithSummary("Delete a gig.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
