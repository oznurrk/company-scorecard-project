using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanyScorecard.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Collections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "CollectedOn",
                table: "RevenueLines",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "RevenueLines",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CollectedOn",
                table: "RevenueLines");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "RevenueLines");
        }
    }
}
