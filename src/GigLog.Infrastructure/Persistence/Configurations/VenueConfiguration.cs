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
        builder.HasIndex(v => new { v.Name, v.City }).IsUnique();
    }
}
