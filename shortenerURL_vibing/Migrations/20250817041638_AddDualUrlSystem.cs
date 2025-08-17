using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace shortenerURL_vibing.Migrations
{
    /// <inheritdoc />
    public partial class AddDualUrlSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("0498eba0-2150-4356-8ddb-0541f9118ffe"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("91828314-fc8f-45cd-9d86-9849d46ebe79"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("b411f8f3-e71b-4eef-9c33-4439d72521b2"));

            migrationBuilder.CreateTable(
                name: "ShortUrls",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OriginalUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    NormalizeUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    UsageCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShortUrls", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CreatedUrls",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShortUrlId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreatedUrls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CreatedUrls_ShortUrls_ShortUrlId",
                        column: x => x.ShortUrlId,
                        principalTable: "ShortUrls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CreatedUrls_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("556a723b-9659-4a36-9310-94a1d679a036"), "Read Only", "Guest" },
                    { new Guid("69d656e6-78e0-4fc5-be9f-86c6e74cae68"), "Full Access", "Admin" },
                    { new Guid("831390fb-c4f9-47b0-86b8-30be9a5bf96a"), "Standard Access", "User" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CreatedUrls_IsActive",
                table: "CreatedUrls",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_CreatedUrls_ShortUrlId",
                table: "CreatedUrls",
                column: "ShortUrlId");

            migrationBuilder.CreateIndex(
                name: "IX_CreatedUrls_UserId",
                table: "CreatedUrls",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CreatedUrls_UserId_ShortUrlId",
                table: "CreatedUrls",
                columns: new[] { "UserId", "ShortUrlId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_Code",
                table: "ShortUrls",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_IsActive",
                table: "ShortUrls",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_NormalizeUrl",
                table: "ShortUrls",
                column: "NormalizeUrl");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CreatedUrls");

            migrationBuilder.DropTable(
                name: "ShortUrls");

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

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("0498eba0-2150-4356-8ddb-0541f9118ffe"), "Full Access", "Admin" },
                    { new Guid("91828314-fc8f-45cd-9d86-9849d46ebe79"), "Read Only", "Guest" },
                    { new Guid("b411f8f3-e71b-4eef-9c33-4439d72521b2"), "Standard Access", "User" }
                });
        }
    }
}
