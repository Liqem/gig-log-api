using GigLog.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GigLog.Infrastructure.Persistence.Configurations;

internal sealed class GigConfiguration : IEntityTypeConfiguration<Gig>
{
    public void Configure(EntityTypeBuilder<Gig> builder)
    {
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Notes).HasMaxLength(Gig.MaxNotesLength);
        builder.ToTable(t => t.HasCheckConstraint("ck_gigs_rating", $"rating BETWEEN {Gig.MinRating} AND {Gig.MaxRating}"));

        builder.HasOne(g => g.Venue)
            .WithMany()
            .HasForeignKey(g => g.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(g => g.Artists)
            .WithMany()
            .UsingEntity(join => join.ToTable("gig_artists"));
        builder.Navigation(g => g.Artists).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(g => g.Date);
    }
}
