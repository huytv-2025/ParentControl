using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParentControl.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceActivityFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApplicationName",
                table: "NotificationDevices",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "BrowserName",
                table: "NotificationDevices",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsBrowserActive",
                table: "NotificationDevices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "UsageSeconds",
                table: "NotificationDevices",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "WindowTitle",
                table: "NotificationDevices",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApplicationName",
                table: "NotificationDevices");

            migrationBuilder.DropColumn(
                name: "BrowserName",
                table: "NotificationDevices");

            migrationBuilder.DropColumn(
                name: "IsBrowserActive",
                table: "NotificationDevices");

            migrationBuilder.DropColumn(
                name: "UsageSeconds",
                table: "NotificationDevices");

            migrationBuilder.DropColumn(
                name: "WindowTitle",
                table: "NotificationDevices");
        }
    }
}
