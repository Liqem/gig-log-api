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
            .UsingEntity<Dictionary<string, object>>(
                "gig_artists",
                artist => artist.HasOne<Artist>().WithMany().HasForeignKey("artist_id").OnDelete(DeleteBehavior.Restrict),
                gig => gig.HasOne<Gig>().WithMany().HasForeignKey("gig_id"));
        builder.Navigation(g => g.Artists).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(g => g.Date);
    }
}
