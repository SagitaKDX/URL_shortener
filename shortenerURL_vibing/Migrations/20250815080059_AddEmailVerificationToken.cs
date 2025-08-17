using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace shortenerURL_vibing.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailVerificationToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("4a2b78b6-b06f-4df4-9437-7ed113fd911a"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("68ca820a-fa35-43b4-b4a9-2ed3d5dd7227"));

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("9de63eb9-24b0-4efa-b64d-94a3dd756dc0"));

            migrationBuilder.CreateTable(
                name: "EmailVerificationTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Token = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Used = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    MethodType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true, defaultValue: "EmailVerification")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailVerificationTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmailVerificationTokens_Users_UserId",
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
                    { new Guid("0498eba0-2150-4356-8ddb-0541f9118ffe"), "Full Access", "Admin" },
                    { new Guid("91828314-fc8f-45cd-9d86-9849d46ebe79"), "Read Only", "Guest" },
                    { new Guid("b411f8f3-e71b-4eef-9c33-4439d72521b2"), "Standard Access", "User" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmailVerificationTokens_Token",
                table: "EmailVerificationTokens",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmailVerificationTokens_UserId_Used",
                table: "EmailVerificationTokens",
                columns: new[] { "UserId", "Used" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailVerificationTokens");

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

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "MethodType", "Name" },
                values: new object[,]
                {
                    { new Guid("4a2b78b6-b06f-4df4-9437-7ed113fd911a"), "Full Access", "Admin" },
                    { new Guid("68ca820a-fa35-43b4-b4a9-2ed3d5dd7227"), "Read Only", "Guest" },
                    { new Guid("9de63eb9-24b0-4efa-b64d-94a3dd756dc0"), "Standard Access", "User" }
                });
        }
    }
}
