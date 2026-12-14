using GigLog.Application.Venues;

namespace GigLog.Api.Endpoints;

internal static class VenueEndpoints
{
    public static IEndpointRouteBuilder MapVenueEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/venues").WithTags("Venues");

        group.MapGet("/", async (VenueService service, CancellationToken ct) =>
                TypedResults.Ok(await service.ListAsync(ct)))
            .WithName("ListVenues")
            .WithSummary("List all venues, ordered by name then city.");

        group.MapGet("/{id:int}", async (int id, VenueService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetAsync(id, ct)))
            .WithName("GetVenue")
            .WithSummary("Get one venue.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (VenueRequest request, VenueService service, CancellationToken ct) =>
            {
                var created = await service.CreateAsync(request, ct);
                return TypedResults.CreatedAtRoute(created, "GetVenue", new { id = created.Id });
            })
            .WithName("CreateVenue")
            .WithSummary("Add a venue. The name and city together must be unique, ignoring case.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:int}", async (int id, VenueRequest request, VenueService service, CancellationToken ct) =>
                TypedResults.Ok(await service.UpdateAsync(id, request, ct)))
            .WithName("UpdateVenue")
            .WithSummary("Update a venue.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", async (int id, VenueService service, CancellationToken ct) =>
            {
                await service.DeleteAsync(id, ct);
                return TypedResults.NoContent();
            })
            .WithName("DeleteVenue")
            .WithSummary("Delete a venue that has no gigs.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
