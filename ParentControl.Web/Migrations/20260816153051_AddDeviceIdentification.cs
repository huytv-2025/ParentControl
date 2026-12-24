using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParentControl.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceIdentification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeviceId",
                table: "NotificationDevices",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Platform",
                table: "NotificationDevices",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeviceId",
                table: "NotificationDevices");

            migrationBuilder.DropColumn(
                name: "Platform",
                table: "NotificationDevices");
        }
    }
}
