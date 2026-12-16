using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoodBad.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAspectDimension : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Dimension",
                table: "Aspects",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Dimension",
                table: "Aspects");
        }
    }
}
