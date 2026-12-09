using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords.Migrations;

/// <summary>作業記録を保存するTimeRecordsテーブルの初期スキーマを定義します。</summary>
public partial class _20261201151923_InitialTimeRecordDatabase : Migration
{
    /// <summary>作業記録の識別子、開始時刻、任意の終了時刻を保存するテーブルを作成します。</summary>
    /// <param name="migrationBuilder">スキーマの変更操作を組み立てるビルダー。</param>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TimeRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                EndedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TimeRecords", x => x.Id);
            });
    }

    /// <summary>初期スキーマで作成した作業記録テーブルを削除します。</summary>
    /// <param name="migrationBuilder">スキーマを元に戻す変更操作を組み立てるビルダー。</param>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TimeRecords");
    }
}
