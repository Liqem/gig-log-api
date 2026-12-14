using GigLog.Application.Common;
using GigLog.Domain;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace GigLog.Infrastructure.Persistence;

public sealed class GigLogDbContext(DbContextOptions<GigLogDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Artist> Artists => Set<Artist>();

    public DbSet<Venue> Venues => Set<Venue>();

    public DbSet<Gig> Gigs => Set<Gig>();

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent request saved the same name between our check and this save.
            throw new ConflictException("The record clashes with one that already exists.", exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GigLogDbContext).Assembly);
}
