using System.Diagnostics.CodeAnalysis;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GigLog.Infrastructure.Persistence;

/// <summary>
/// Lets the dotnet-ef tool create the context to add migrations. Adding a migration never
/// connects to the database, so the connection string here is only a placeholder.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only used by the dotnet-ef tool at design time.")]
internal sealed class GigLogDbContextFactory : IDesignTimeDbContextFactory<GigLogDbContext>
{
    public GigLogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<GigLogDbContext>();
        DependencyInjection.Configure(options, "Host=localhost;Database=giglog");
        return new GigLogDbContext(options.Options);
    }
}
