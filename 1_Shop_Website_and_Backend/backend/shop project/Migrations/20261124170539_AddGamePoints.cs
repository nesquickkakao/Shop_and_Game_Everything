using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace shop_project.Migrations
{
    /// <inheritdoc />
    public partial class AddGamePoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GamePoints",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "GamePointsAmount",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "GamePointsGranted",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GamePoints",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "GamePointsAmount",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "GamePointsGranted",
                table: "Orders");
        }
    }
}
