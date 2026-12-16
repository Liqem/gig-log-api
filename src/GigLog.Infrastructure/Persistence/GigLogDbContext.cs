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
        catch (DbUpdateConcurrencyException exception)
        {
            // Another request deleted the record after this one loaded it.
            throw new ConflictException("The record was changed or deleted by another request.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent request saved the same name between our check and this save.
            throw new ConflictException("The record clashes with one that already exists.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation
            })
        {
            // A concurrent request deleted a record this one refers to, or started using one this one deletes.
            throw new ConflictException("The record is linked to one that another request has just changed.", exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GigLogDbContext).Assembly);
}
