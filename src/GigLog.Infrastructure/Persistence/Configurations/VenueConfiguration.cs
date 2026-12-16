using GigLog.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GigLog.Infrastructure.Persistence.Configurations;

internal sealed class VenueConfiguration : IEntityTypeConfiguration<Venue>
{
    public void Configure(EntityTypeBuilder<Venue> builder)
    {
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Name).HasMaxLength(Venue.MaxNameLength).IsRequired();
        builder.Property(v => v.City).HasMaxLength(Venue.MaxCityLength).IsRequired();

        // The unique index is on (lower(name), lower(city)). EF Core cannot model an index on an
        // expression, so it is created with SQL in the ProtectNamesAndLineUps migration.
    }
}
