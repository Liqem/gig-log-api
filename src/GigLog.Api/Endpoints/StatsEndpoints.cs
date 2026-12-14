using GigLog.Application.Stats;

namespace GigLog.Api.Endpoints;

internal static class StatsEndpoints
{
    public static IEndpointRouteBuilder MapStatsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/stats", async (int? top, StatsService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetAsync(top ?? StatsService.DefaultTop, ct)))
            .WithTags("Stats")
            .WithName("GetStats")
            .WithSummary("Gigs per year, the most seen artists (top, default 5, max 50) and the average rating per venue.")
            .ProducesValidationProblem();

        return app;
    }
}
