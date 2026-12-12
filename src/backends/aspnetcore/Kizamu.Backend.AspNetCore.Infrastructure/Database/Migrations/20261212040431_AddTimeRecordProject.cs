using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kizamu.Backend.AspNetCore.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261212040431_AddTimeRecordProject : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ProjectId",
            table: "TimeRecords",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ProjectName",
            table: "TimeRecords",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ProjectId",
            table: "TimeRecords");

        migrationBuilder.DropColumn(
            name: "ProjectName",
            table: "TimeRecords");
    }
}
