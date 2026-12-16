using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace shop_project.Migrations
{
    /// <inheritdoc />
    public partial class AddUsername : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Username",
                table: "Users",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            // Existing accounts get a user name made from the first part of their email address
            // (a number is added when two accounts would end up with the same name), so the unique index can be created.
            migrationBuilder.Sql(@"
WITH c AS (
    SELECT Id, REPLACE(REPLACE(REPLACE(REPLACE(LEFT(Email, CHARINDEX('@', Email + '@') - 1), '.', '_'), '-', '_'), '+', '_'), ' ', '_') AS cleaned FROM Users
), b AS (
    SELECT Id, CASE WHEN LEN(cleaned) < 3 THEN 'user' + CAST(Id AS nvarchar(10)) ELSE LEFT(cleaned, 20) END AS base FROM c
), r AS (
    SELECT Id, base, ROW_NUMBER() OVER (PARTITION BY base ORDER BY Id) AS n FROM b
)
UPDATE Users SET Username = CASE WHEN r.n = 1 THEN r.base ELSE LEFT(r.base, 12) + '_' + CAST(r.Id AS nvarchar(8)) END
FROM Users INNER JOIN r ON r.Id = Users.Id;");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Username",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Username",
                table: "Users");
        }
    }
}
