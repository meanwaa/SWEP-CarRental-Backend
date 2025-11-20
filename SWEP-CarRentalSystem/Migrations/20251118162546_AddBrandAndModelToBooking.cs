using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SWEP_CarRentalSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddBrandAndModelToBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 18, 23, 25, 45, 732, DateTimeKind.Local).AddTicks(4871));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 18, 23, 25, 45, 732, DateTimeKind.Local).AddTicks(4882));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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
    }
}
