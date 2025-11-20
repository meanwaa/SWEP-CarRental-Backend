using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SWEP_CarRentalSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddImageToVehicle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Vehicles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 19, 20, 1, 39, 618, DateTimeKind.Local).AddTicks(7063));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 19, 20, 1, 39, 618, DateTimeKind.Local).AddTicks(7074));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Vehicles");

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 19, 19, 9, 3, 908, DateTimeKind.Local).AddTicks(8539));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 19, 19, 9, 3, 908, DateTimeKind.Local).AddTicks(8554));
        }
    }
}
