using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords.Migrations;

/// <inheritdoc />
public partial class _20261201151923_InitialTimeRecordDatabase : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TimeRecords",
            columns: table => new
            {
                Sequence = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                EndedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TimeRecords", x => x.Sequence);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TimeRecords_Id",
            table: "TimeRecords",
            column: "Id",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TimeRecords");
    }
}
