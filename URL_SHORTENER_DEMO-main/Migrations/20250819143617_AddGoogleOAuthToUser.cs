using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace shortenerURL_vibing.Migrations
{
    /// <inheritdoc />
    public partial class AddGoogleOAuthToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("0ba01884-7cc2-4cc9-9ea7-ef81f9a21b6f"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("b25ebef9-9318-40c8-87b1-4b18382ba0c8"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("c74e54be-1ff8-4327-891a-ba83542a7f79"));

            migrationBuilder.AddColumn<string>(
                name: "GoogleOAuthId",
                table: "Users",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsOAuthUser",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("b79d9f94-4279-47fe-89b4-107c465a62d4"), "Read Only", "Guest" },
                    { new Guid("c67f86bd-de48-4eb5-b4a3-27c9bc959c9f"), "Standard Access", "User" },
                    { new Guid("caaa2800-d36e-45b8-bb11-fbb8d76be30b"), "Full Access", "Admin" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("b79d9f94-4279-47fe-89b4-107c465a62d4"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("c67f86bd-de48-4eb5-b4a3-27c9bc959c9f"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("caaa2800-d36e-45b8-bb11-fbb8d76be30b"));

            migrationBuilder.DropColumn(
                name: "GoogleOAuthId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsOAuthUser",
                table: "Users");

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("0ba01884-7cc2-4cc9-9ea7-ef81f9a21b6f"), "Standard Access", "User" },
                    { new Guid("b25ebef9-9318-40c8-87b1-4b18382ba0c8"), "Full Access", "Admin" },
                    { new Guid("c74e54be-1ff8-4327-891a-ba83542a7f79"), "Read Only", "Guest" }
                });
        }
    }
}
