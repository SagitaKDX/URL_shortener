using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace shortenerURL_vibing.Migrations
{
    /// <inheritdoc />
    public partial class DropCreatedDateFromShortUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("01f10679-0587-4bf5-a3d5-4a9a0683fa4f"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("2b164c30-4e9a-484e-a631-02711c2df991"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("5480f12f-5119-4aff-9815-86f0e0774046"));

            // Drop the CreatedDate index first (if it exists)
            migrationBuilder.DropIndex(
                name: "IX_ShortUrls_CreatedDate",
                table: "ShortUrls");

            // Drop the CreatedDate column from ShortUrls table
            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "ShortUrls");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            // Add back the CreatedDate column to ShortUrls table
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "ShortUrls",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()");

            // Create the index back
            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_CreatedDate",
                table: "ShortUrls",
                column: "CreatedDate");

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("01f10679-0587-4bf5-a3d5-4a9a0683fa4f"), "Standard Access", "User" },
                    { new Guid("2b164c30-4e9a-484e-a631-02711c2df991"), "Full Access", "Admin" },
                    { new Guid("5480f12f-5119-4aff-9815-86f0e0774046"), "Read Only", "Guest" }
                });
        }
    }
}
