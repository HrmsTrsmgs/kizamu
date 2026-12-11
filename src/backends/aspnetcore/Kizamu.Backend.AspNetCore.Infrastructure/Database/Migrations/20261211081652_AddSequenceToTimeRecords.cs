using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kizamu.Backend.AspNetCore.Infrastructure.Database.Migrations;

/// <summary>作業記録の主キーを識別子から保存順の連番へ移し、識別子には一意索引を設定します。</summary>
public partial class _20261211081652_AddSequenceToTimeRecords : Migration
{
    /// <summary>保存済みの記録を保ったままSequence列を追加して主キーにし、識別子の一意索引を作成します。</summary>
    /// <param name="migrationBuilder">スキーマの変更操作を組み立てるビルダー。</param>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_TimeRecords",
            table: "TimeRecords");

        migrationBuilder.AddColumn<long>(
            name: "Sequence",
            table: "TimeRecords",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0L)
            .Annotation("Sqlite:Autoincrement", true);

        migrationBuilder.AddPrimaryKey(
            name: "PK_TimeRecords",
            table: "TimeRecords",
            column: "Sequence");

        migrationBuilder.CreateIndex(
            name: "IX_TimeRecords_Id",
            table: "TimeRecords",
            column: "Id",
            unique: true);
    }

    /// <summary>Sequence列と識別子の一意索引を削除して、識別子を主キーに戻します。</summary>
    /// <param name="migrationBuilder">スキーマを元に戻す変更操作を組み立てるビルダー。</param>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_TimeRecords",
            table: "TimeRecords");

        migrationBuilder.DropIndex(
            name: "IX_TimeRecords_Id",
            table: "TimeRecords");

        migrationBuilder.DropColumn(
            name: "Sequence",
            table: "TimeRecords");

        migrationBuilder.AddPrimaryKey(
            name: "PK_TimeRecords",
            table: "TimeRecords",
            column: "Id");
    }
}
