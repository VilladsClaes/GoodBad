using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoodBad.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWishListIntents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Intent",
                table: "ProductLists",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Intent",
                table: "ProductLists");
        }
    }
}
