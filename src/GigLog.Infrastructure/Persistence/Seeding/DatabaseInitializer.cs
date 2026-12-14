using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GigLog.Infrastructure.Persistence.Seeding;

public static class DatabaseInitializer
{
    /// <summary>Applies migrations and seeds sample data, as configured in <see cref="DatabaseOptions"/>.</summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var db = scope.ServiceProvider.GetRequiredService<GigLogDbContext>();

        if (options.MigrateOnStartup)
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        if (options.SeedSampleData)
        {
            await SampleData.SeedAsync(db, cancellationToken);
        }
    }
}
