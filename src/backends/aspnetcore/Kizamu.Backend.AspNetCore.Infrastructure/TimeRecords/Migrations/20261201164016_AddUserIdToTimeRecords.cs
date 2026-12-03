using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords.Migrations;

/// <inheritdoc />
public partial class _20261201164016_AddUserIdToTimeRecords : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "UserId",
            table: "TimeRecords",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "UserId",
            table: "TimeRecords");
    }
}
