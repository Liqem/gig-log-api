using GigLog.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GigLog.Infrastructure.Persistence.Configurations;

internal sealed class ArtistConfiguration : IEntityTypeConfiguration<Artist>
{
    public void Configure(EntityTypeBuilder<Artist> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Name).HasMaxLength(Artist.MaxNameLength).IsRequired();

        // The unique index is on lower(name). EF Core cannot model an index on an expression,
        // so it is created with SQL in the ProtectNamesAndLineUps migration.
    }
}
