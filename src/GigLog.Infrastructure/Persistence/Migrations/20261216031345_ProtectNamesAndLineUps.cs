using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GigLog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProtectNamesAndLineUps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_gig_artists_artists_artist_id",
                table: "gig_artists");

            migrationBuilder.DropIndex(
                name: "ix_venues_name_city",
                table: "venues");

            migrationBuilder.DropIndex(
                name: "ix_artists_name",
                table: "artists");

            migrationBuilder.AddForeignKey(
                name: "fk_gig_artists_artists_artist_id",
                table: "gig_artists",
                column: "artist_id",
                principalTable: "artists",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // EF Core cannot model an index on an expression, so these two are written by hand.
            migrationBuilder.Sql("CREATE UNIQUE INDEX ix_artists_lower_name ON artists (lower(name));");
            migrationBuilder.Sql("CREATE UNIQUE INDEX ix_venues_lower_name_lower_city ON venues (lower(name), lower(city));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX ix_venues_lower_name_lower_city;");
            migrationBuilder.Sql("DROP INDEX ix_artists_lower_name;");

            migrationBuilder.DropForeignKey(
                name: "fk_gig_artists_artists_artist_id",
                table: "gig_artists");

            migrationBuilder.CreateIndex(
                name: "ix_venues_name_city",
                table: "venues",
                columns: new[] { "name", "city" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_artists_name",
                table: "artists",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_gig_artists_artists_artist_id",
                table: "gig_artists",
                column: "artist_id",
                principalTable: "artists",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
