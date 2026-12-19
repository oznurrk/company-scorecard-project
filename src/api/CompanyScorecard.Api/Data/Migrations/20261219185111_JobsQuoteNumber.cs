using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanyScorecard.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class JobsQuoteNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QuoteNumber",
                table: "Jobs",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "QuoteNumber",
                table: "Jobs");
        }
    }
}
