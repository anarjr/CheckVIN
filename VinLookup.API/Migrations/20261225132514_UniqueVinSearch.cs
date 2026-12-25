using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VinLookup.API.Migrations
{
    /// <inheritdoc />
    public partial class UniqueVinSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keeps the newest row of each VIN; the index cannot be created over duplicates.
            migrationBuilder.Sql("""
                WITH Ranked AS (
                    SELECT ROW_NUMBER() OVER (PARTITION BY Vin ORDER BY SearchedAt DESC, Id DESC) AS RowNumber
                    FROM VinSearches)
                DELETE FROM Ranked WHERE RowNumber > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_VinSearches_Vin",
                table: "VinSearches",
                column: "Vin",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VinSearches_Vin",
                table: "VinSearches");
        }
    }
}
