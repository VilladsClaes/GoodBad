using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoodBad.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSharingEconomy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UsageFrequency",
                table: "Reviews",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Shareability",
                table: "Categories",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UsageFrequency",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "Shareability",
                table: "Categories");
        }
    }
}
