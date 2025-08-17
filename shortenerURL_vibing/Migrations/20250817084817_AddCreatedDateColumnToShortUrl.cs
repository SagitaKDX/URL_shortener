using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace shortenerURL_vibing.Migrations
{
    /// <inheritdoc />
    public partial class AddCreatedDateColumnToShortUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("11dcf9f0-4c4f-45c8-b687-53b345c07416"), "Standard Access", "User" },
                    { new Guid("4765cfb9-67aa-46dd-9acd-926aba9692fe"), "Full Access", "Admin" },
                    { new Guid("8ce9f640-de01-4ae9-8588-8ed6e077af96"), "Read Only", "Guest" }
                });
        }
    }
}
