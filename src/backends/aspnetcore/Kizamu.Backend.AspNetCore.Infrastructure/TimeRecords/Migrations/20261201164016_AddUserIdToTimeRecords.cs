using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords.Migrations;

/// <summary>作業記録の保存形式に利用者識別子の列を追加します。</summary>
public partial class _20261201164016_AddUserIdToTimeRecords : Migration
{
    /// <summary>作業記録テーブルにnullを許容する利用者識別子の列を追加します。</summary>
    /// <param name="migrationBuilder">スキーマの変更操作を組み立てるビルダー。</param>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "UserId",
            table: "TimeRecords",
            type: "TEXT",
            nullable: true);
    }

    /// <summary>追加した利用者識別子の列を削除して、以前の保存形式に戻します。</summary>
    /// <param name="migrationBuilder">スキーマを元に戻す変更操作を組み立てるビルダー。</param>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "UserId",
            table: "TimeRecords");
    }
}
