using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SWEP_CarRentalSystem.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 18, 16, 22, 33, 338, DateTimeKind.Local).AddTicks(332));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 18, 16, 22, 33, 338, DateTimeKind.Local).AddTicks(345));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 17, 2, 3, 2, 825, DateTimeKind.Local).AddTicks(2572));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 17, 2, 3, 2, 825, DateTimeKind.Local).AddTicks(2588));
        }
    }
}
