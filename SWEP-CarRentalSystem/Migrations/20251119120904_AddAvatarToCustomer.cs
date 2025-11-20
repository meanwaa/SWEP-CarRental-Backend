using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SWEP_CarRentalSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddAvatarToCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvatarUrl",
                table: "Customers",
                type: "nvarchar(max)",
                nullable: true);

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvatarUrl",
                table: "Customers");

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 19, 13, 54, 12, 57, DateTimeKind.Local).AddTicks(9961));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "RoleId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 19, 13, 54, 12, 57, DateTimeKind.Local).AddTicks(9979));
        }
    }
}
