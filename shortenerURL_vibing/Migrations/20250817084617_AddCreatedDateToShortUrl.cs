using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace shortenerURL_vibing.Migrations
{
    /// <inheritdoc />
    public partial class AddCreatedDateToShortUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("556a723b-9659-4a36-9310-94a1d679a036"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("69d656e6-78e0-4fc5-be9f-86c6e74cae68"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("831390fb-c4f9-47b0-86b8-30be9a5bf96a"));

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "ShortUrls",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()");

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("11dcf9f0-4c4f-45c8-b687-53b345c07416"), "Standard Access", "User" },
                    { new Guid("4765cfb9-67aa-46dd-9acd-926aba9692fe"), "Full Access", "Admin" },
                    { new Guid("8ce9f640-de01-4ae9-8588-8ed6e077af96"), "Read Only", "Guest" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_CreatedDate",
                table: "ShortUrls",
                column: "CreatedDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShortUrls_CreatedDate",
                table: "ShortUrls");

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("11dcf9f0-4c4f-45c8-b687-53b345c07416"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("4765cfb9-67aa-46dd-9acd-926aba9692fe"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("8ce9f640-de01-4ae9-8588-8ed6e077af96"));

            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "ShortUrls");

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("556a723b-9659-4a36-9310-94a1d679a036"), "Read Only", "Guest" },
                    { new Guid("69d656e6-78e0-4fc5-be9f-86c6e74cae68"), "Full Access", "Admin" },
                    { new Guid("831390fb-c4f9-47b0-86b8-30be9a5bf96a"), "Standard Access", "User" }
                });
        }
    }
}
