using CAPNEXAAPI.DataAccess;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CAPNEXAAPI.DataAccess.Migrations;

public partial class AddMilestoneSubmissionStorage : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Submissions_MilestoneId", table: "Submissions");
        migrationBuilder.RenameColumn(name: "FilePath", table: "Submissions", newName: "StorageKey");
        migrationBuilder.AlterColumn<string>(name: "StorageKey", table: "Submissions", type: "nvarchar(1024)", maxLength: 1024, nullable: true, oldClrType: typeof(string), oldType: "nvarchar(max)", oldNullable: true);
        migrationBuilder.AlterColumn<string>(name: "FileName", table: "Submissions", type: "nvarchar(255)", maxLength: 255, nullable: true, oldClrType: typeof(string), oldType: "nvarchar(max)", oldNullable: true);
        migrationBuilder.AddColumn<string>(name: "ContentType", table: "Submissions", type: "nvarchar(150)", maxLength: 150, nullable: true);
        migrationBuilder.AddColumn<long>(name: "FileSizeBytes", table: "Submissions", type: "bigint", nullable: true);
        migrationBuilder.AddColumn<string>(name: "Sha256", table: "Submissions", type: "nvarchar(64)", maxLength: 64, nullable: true);
        migrationBuilder.AddColumn<string>(name: "UploadedByUserId", table: "Submissions", type: "nvarchar(450)", nullable: true);

        migrationBuilder.Sql(@"
WITH Ranked AS (
    SELECT Id, ROW_NUMBER() OVER (PARTITION BY MilestoneId ORDER BY SubmittedAt, Id) AS NewVersion
    FROM Submissions
)
UPDATE s SET Version = r.NewVersion
FROM Submissions s INNER JOIN Ranked r ON s.Id = r.Id;");

        migrationBuilder.CreateIndex(name: "IX_Submissions_MilestoneId_Version", table: "Submissions", columns: new[] { "MilestoneId", "Version" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_Submissions_UploadedByUserId", table: "Submissions", column: "UploadedByUserId");
        migrationBuilder.AddForeignKey(name: "FK_Submissions_AspNetUsers_UploadedByUserId", table: "Submissions", column: "UploadedByUserId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_Submissions_AspNetUsers_UploadedByUserId", table: "Submissions");
        migrationBuilder.DropIndex(name: "IX_Submissions_MilestoneId_Version", table: "Submissions");
        migrationBuilder.DropIndex(name: "IX_Submissions_UploadedByUserId", table: "Submissions");
        migrationBuilder.DropColumn(name: "ContentType", table: "Submissions");
        migrationBuilder.DropColumn(name: "FileSizeBytes", table: "Submissions");
        migrationBuilder.DropColumn(name: "Sha256", table: "Submissions");
        migrationBuilder.DropColumn(name: "UploadedByUserId", table: "Submissions");
        migrationBuilder.CreateIndex(name: "IX_Submissions_MilestoneId", table: "Submissions", column: "MilestoneId");
        migrationBuilder.AlterColumn<string>(name: "StorageKey", table: "Submissions", type: "nvarchar(max)", nullable: true, oldClrType: typeof(string), oldType: "nvarchar(1024)", oldMaxLength: 1024, oldNullable: true);
        migrationBuilder.AlterColumn<string>(name: "FileName", table: "Submissions", type: "nvarchar(max)", nullable: true, oldClrType: typeof(string), oldType: "nvarchar(255)", oldMaxLength: 255, oldNullable: true);
        migrationBuilder.RenameColumn(name: "StorageKey", table: "Submissions", newName: "FilePath");
    }
}
