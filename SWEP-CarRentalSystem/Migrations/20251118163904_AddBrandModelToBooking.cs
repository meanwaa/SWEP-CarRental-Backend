using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SWEP_CarRentalSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddBrandModelToBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Model",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 18, 23, 39, 4, 208, DateTimeKind.Local).AddTicks(7905));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 18, 23, 39, 4, 208, DateTimeKind.Local).AddTicks(7916));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "Model",
                table: "Bookings");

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
    }
}
