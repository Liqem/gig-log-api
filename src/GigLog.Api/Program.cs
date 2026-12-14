using GigLog.Api.Endpoints;
using GigLog.Api.ErrorHandling;
using GigLog.Application;
using GigLog.Infrastructure;
using GigLog.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "Gig Log API";
    document.Info.Description = "A personal log of concerts: artists, venues, gigs and stats.";
    return Task.CompletedTask;
}));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Gig Log API v1"));
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapHealthChecks("/health");

app.MapArtistEndpoints();
app.MapVenueEndpoints();
app.MapGigEndpoints();
app.MapStatsEndpoints();

await app.Services.InitialiseDatabaseAsync();
await app.RunAsync();
