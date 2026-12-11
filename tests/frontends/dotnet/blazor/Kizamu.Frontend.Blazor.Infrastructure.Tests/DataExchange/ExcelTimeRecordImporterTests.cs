using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Marimo.SpreadsheetAsData;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// Excel からの作業記録の読み取りを検証します。
/// </summary>
public sealed class ExcelTimeRecordImporterTests
{
    /// <summary>
    /// Excel の開始日時を日本時間として読み取ることを確認します。
    /// </summary>
    [Fact]
    public void Excelの開始日時を日本時間として読み取ります()
    {
        using var 記入例 = ArrangeSample();

        var 記録 = ExcelTimeRecordImporter.Import(記入例).First();

        記録.StartedAt.DateTime.Should().Be(new DateTime(2026, 11, 30, 9, 15, 20));
        記録.StartedAt.Offset.Should().Be(TimeSpan.FromHours(9));
    }

    /// <summary>
    /// Excel の終了日時を日本時間として読み取ることを確認します。
    /// </summary>
    [Fact]
    public void Excelの終了日時を日本時間として読み取ります()
    {
        using var 記入例 = ArrangeSample();

        var 記録 = ExcelTimeRecordImporter.Import(記入例).First();

        記録.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
        記録.EndedAt.Value.Offset.Should().Be(TimeSpan.FromHours(9));
    }

    /// <summary>
    /// 終了日時が空欄の記録を日本時間の開始日時と終了日時なしで読み取ることを確認します。
    /// </summary>
    [Fact]
    public void 終了日時が空欄の記録を読み取ります()
    {
        using var 記入例 = ArrangeSample();

        var 記録 = ExcelTimeRecordImporter.Import(記入例).Skip(1).First();

        記録.StartedAt.DateTime.Should().Be(new DateTime(2026, 11, 30, 13, 0, 0));
        記録.StartedAt.Offset.Should().Be(TimeSpan.FromHours(9));
        記録.EndedAt.Should().BeNull();
    }

    /// <summary>
    /// 空の標準 Excel ひな型からは作業記録が生成されないことを確認します。
    /// </summary>
    [Fact]
    public void 空の標準Excelひな型を取り込むと作業記録は0件です()
    {
        using var 標準ひな型 = ArrangeFor空の標準Excelひな型を取り込むと作業記録は0件です();

        ExcelTimeRecordImporter.Import(標準ひな型).Should().BeEmpty();
    }

    /// <summary>
    /// 製品が配布する標準 Excel ひな型を読み取り用に開きます。
    /// </summary>
    static FileStream ArrangeFor空の標準Excelひな型を取り込むと作業記録は0件です()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));

    /// <summary>
    /// 開始日時が空欄で終了日時が入力された行は作業記録として取り込まないことを確認します。
    /// </summary>
    [Fact]
    public void 開始日時が空欄で終了日時が入力された行は取り込みません()
    {
        using var ひな型 = ArrangeFor開始日時が空欄で終了日時が入力された行は取り込みません();

        ExcelTimeRecordImporter.Import(ひな型).Should().BeEmpty();
    }

    /// <summary>
    /// 標準ひな型の開始日時を空欄のまま終了日時を入力します。
    /// </summary>
    static MemoryStream ArrangeFor開始日時が空欄で終了日時が入力された行は取り込みません()
    {
        using var 元ひな型 = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));
        using var ブック = Workbook.Open(元ひな型);
        ブック.Tables["TimeRecords"].Rows.Single()["終了日時"].Value = new DateTime(2026, 11, 30, 10, 45, 31);
        var ひな型 = new MemoryStream();
        ブック.SaveAs(ひな型);
        ひな型.Position = 0;
        return ひな型;
    }

    /// <summary>
    /// 記入済みの標準 Excel ファイルで有効な終了日時に変更して保存すると、取り込み時に変更後の値が使われることを確認します。
    /// </summary>
    [Fact]
    public void Excelで終了日時を変更してから取り込むと変更後の日時になります()
    {
        var 最初の開始日時 = new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9));
        var 変更後の終了日時 = new DateTimeOffset(2026, 11, 30, 11, 15, 20, TimeSpan.FromHours(9));
        using var 編集済みの記入例 = ArrangeForExcelで終了日時を変更してから取り込むと変更後の日時になります();

        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(編集済みの記入例).Single(it => it.StartedAt == 最初の開始日時);

        取り込んだ記録.EndedAt.Should().Be(変更後の終了日時);
    }

    /// <summary>
    /// 記入例の最初の作業記録の終了日時を、Excel で 11:15:20 に変更して保存したファイルを開きます。
    /// </summary>
    static FileStream ArrangeForExcelで終了日時を変更してから取り込むと変更後の日時になります()
        => ArrangeSample("KizamuDataSampleWithEditedEndedAt.xlsx");

    /// <summary>
    /// プロジェクト表に空の行が複数あっても、作業記録を取り込めることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表に空の行が2行あるExcelからも作業記録を取り込めます()
    {
        var 開始日時 = new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9));
        using var 空行のあるブック = ArrangeForプロジェクト表に空の行が2行あるExcelからも作業記録を取り込めます(開始日時);

        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(空行のあるブック);

        取り込んだ記録.Should().ContainSingle(it => it.StartedAt == 開始日時);
    }

    /// <summary>
    /// 作業記録が1件で、プロジェクト表の2行がどちらも空欄の標準 Excel ブックを用意します。
    /// </summary>
    /// <param name="startedAt">作業記録の開始日時。</param>
    /// <returns>用意したブックを先頭から読めるストリーム。</returns>
    static MemoryStream ArrangeForプロジェクト表に空の行が2行あるExcelからも作業記録を取り込めます(DateTimeOffset startedAt)
    {
        using var 標準ひな型 = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));
        using var 出力 = new MemoryStream();
        // プロジェクトを2件出力してプロジェクト表を2行に増やしてから、その2行を空欄にします。
        ExcelTimeRecordExporter.Export(
            [TimeRecord.Start(startedAt)],
            registeredProjects: [new("調査"), new("資料作成")],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;
        using var ブック = Workbook.Open(出力);
        var プロジェクト表 = ブック.Tables["Projects"];
        foreach (var セル in
            from 行 in プロジェクト表.Rows
            from 列 in プロジェクト表.Columns
            select 行[列.Name])
        {
            セル.Value = null;
        }

        var 空行のあるブック = new MemoryStream();
        ブック.SaveAs(空行のあるブック);
        空行のあるブック.Position = 0;
        return 空行のあるブック;
    }

    /// <summary>
    /// 作業記録の行のプロジェクト番号と名前が別のプロジェクトを指すファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact(Skip = "[作業記録とプロジェクトの復元 12] Excelでプロジェクトの番号と名前の整合を検査するときに、番号の列とテストデータを用意し、例外の型と行の通知を決めて本体を書いてから解除します。")]
    public void プロジェクトの番号と名前が食い違う行を含むExcelを取り込むと取り込みのエラーになります() =>
        Assert.Fail(
            "作業記録の行のプロジェクト番号が、プロジェクト表で別の名前を持つプロジェクトを指す Excel を取り込み、取り込みのエラーになることを確認します。");

    /// <summary>
    /// 作業記録の行がプロジェクト表にない番号を指定するファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact(Skip = "[作業記録とプロジェクトの復元 13] Excelでプロジェクト番号の指定先を検査するときに、番号の列とテストデータを用意し、例外の型と行の通知を決めて本体を書いてから解除します。")]
    public void プロジェクト表にない番号を指定した行を含むExcelを取り込むと取り込みのエラーになります() =>
        Assert.Fail("作業記録の行がプロジェクト表にない番号を指定する Excel を取り込み、取り込みのエラーになることを確認します。");

    /// <summary>
    /// 作業記録の行がプロジェクト名だけを指定するファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact(Skip = "[作業記録とプロジェクトの復元 14] Excelで番号のないプロジェクト指定を検査するときに、番号の列とテストデータを用意し、例外の型と行の通知を決めて本体を書いてから解除します。")]
    public void プロジェクト番号が空欄で名前がある行を含むExcelを取り込むと取り込みのエラーになります() =>
        Assert.Fail("作業記録の行のプロジェクト番号が空欄で名前が記入された Excel を取り込み、取り込みのエラーになることを確認します。");

    /// <summary>
    /// プロジェクト表で番号が重複するファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact(Skip = "[作業記録とプロジェクトの復元 15] Excelでプロジェクト番号の重複を検査するときに、番号の列とテストデータを用意し、例外の型と行の通知を決めて本体を書いてから解除します。")]
    public void プロジェクト表の番号が重複したExcelを取り込むと取り込みのエラーになります() =>
        Assert.Fail("プロジェクト表の二つの行が同じ番号を持つ Excel を取り込み、取り込みのエラーになることを確認します。");

    /// <summary>
    /// テストデータの記入済み Excel ブックを開きます。
    /// </summary>
    /// <param name="fileName">開くファイルの名前。省略すると記入例を開きます。</param>
    static FileStream ArrangeSample(string fileName = "KizamuDataSample.xlsx")
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", fileName));
}
