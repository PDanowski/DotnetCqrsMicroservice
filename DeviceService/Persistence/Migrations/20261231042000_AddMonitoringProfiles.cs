using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using DeviceService.Persistence;

#nullable disable

namespace DeviceService.Persistence.Migrations
{
    [DbContext(typeof(DeviceDbContext))]
    [Migration("20261231042000_AddMonitoringProfiles")]
    public partial class AddMonitoringProfiles : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MonitoringProfiles",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonitoringProfiles", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "MonitoredSignals",
                columns: table => new
                {
                    MonitoringProfileCode = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Codename = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonitoredSignals", x => new { x.MonitoringProfileCode, x.Codename });
                    table.ForeignKey(
                        name: "FK_MonitoredSignals_MonitoringProfiles_MonitoringProfileCode",
                        column: x => x.MonitoringProfileCode,
                        principalTable: "MonitoringProfiles",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "MonitoringProfiles",
                columns: new[] { "Code" },
                values: new object[] { "legacy" });

            migrationBuilder.AddColumn<string>(
                name: "MonitoringProfileCode",
                table: "Device",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "legacy");

            migrationBuilder.CreateIndex(
                name: "IX_Device_MonitoringProfileCode",
                table: "Device",
                column: "MonitoringProfileCode");

            migrationBuilder.AddForeignKey(
                name: "FK_Device_MonitoringProfiles_MonitoringProfileCode",
                table: "Device",
                column: "MonitoringProfileCode",
                principalTable: "MonitoringProfiles",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Device_MonitoringProfiles_MonitoringProfileCode",
                table: "Device");

            migrationBuilder.DropTable(name: "MonitoredSignals");
            migrationBuilder.DropTable(name: "MonitoringProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Device_MonitoringProfileCode",
                table: "Device");

            migrationBuilder.DropColumn(
                name: "MonitoringProfileCode",
                table: "Device");
        }
    }
}
