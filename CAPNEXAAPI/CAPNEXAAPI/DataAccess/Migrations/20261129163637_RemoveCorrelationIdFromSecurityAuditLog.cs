using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CAPNEXAAPI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCorrelationIdFromSecurityAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CorrelationId",
                table: "SecurityAuditLogs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CorrelationId",
                table: "SecurityAuditLogs",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);
        }
    }
}
