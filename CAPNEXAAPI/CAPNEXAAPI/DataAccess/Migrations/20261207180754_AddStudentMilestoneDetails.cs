using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CAPNEXAAPI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentMilestoneDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ProgressPercentage",
                table: "Milestones",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                "UPDATE [Milestones] SET [ProgressPercentage] = CASE WHEN [Status] = 'Completed' THEN 100 ELSE 0 END;");

            migrationBuilder.AddColumn<DateTime>(
                name: "StartDate",
                table: "Milestones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SupervisorInstructions",
                table: "Milestones",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MilestoneRequirements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MilestoneId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MilestoneRequirements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MilestoneRequirements_Milestones_MilestoneId",
                        column: x => x.MilestoneId,
                        principalTable: "Milestones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Milestones_ProgressPercentage_Range",
                table: "Milestones",
                sql: "[ProgressPercentage] >= 0 AND [ProgressPercentage] <= 100");

            migrationBuilder.CreateIndex(
                name: "IX_MilestoneRequirements_MilestoneId_Order",
                table: "MilestoneRequirements",
                columns: new[] { "MilestoneId", "Order" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MilestoneRequirements");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Milestones_ProgressPercentage_Range",
                table: "Milestones");

            migrationBuilder.DropColumn(
                name: "ProgressPercentage",
                table: "Milestones");

            migrationBuilder.DropColumn(
                name: "StartDate",
                table: "Milestones");

            migrationBuilder.DropColumn(
                name: "SupervisorInstructions",
                table: "Milestones");
        }
    }
}
