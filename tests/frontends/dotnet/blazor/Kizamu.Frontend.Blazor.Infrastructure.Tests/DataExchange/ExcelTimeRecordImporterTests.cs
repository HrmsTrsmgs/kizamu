using AwesomeAssertions;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Marimo.SpreadsheetAsData;
using ProjectRow = Kizamu.DataExchange.Templates.Spreadsheets.Projects;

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

        var 記録 = ExcelTimeRecordImporter.Import(記入例).TimeRecords.First();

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

        var 記録 = ExcelTimeRecordImporter.Import(記入例).TimeRecords.First();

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

        var 記録 = ExcelTimeRecordImporter.Import(記入例).TimeRecords.Last();

        記録.StartedAt.DateTime.Should().Be(new DateTime(2026, 11, 30, 13, 0, 0));
        記録.StartedAt.Offset.Should().Be(TimeSpan.FromHours(9));
        記録.EndedAt.Should().BeNull();
    }

    /// <summary>
    /// 終了日時列の欠落を、終了日時が空欄の記録と区別して取り込みエラーにすることを確認します。
    /// </summary>
    [Fact]
    public void 作業記録表に終了日時列がないExcelを取り込むと終了日時列のエラーになります()
    {
        using var 記入例 = ArrangeSample("KizamuDataSampleWithoutEndedAt.xlsx");

        var 取り込み = () => ExcelTimeRecordImporter.Import(記入例);

        var エラー = 取り込み.Should().Throw<TableMappingException>();
        エラー.Which.TableName.Should().Be("TimeRecords");
        エラー.Which.ColumnName.Should().Be("終了日時");
    }

    /// <summary>
    /// プロジェクト表がある場合に、アーカイブ済み列の欠落を取り込みエラーとして通知することを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表にアーカイブ済み列がないExcelを取り込むとアーカイブ済み列のエラーになります()
    {
        using var 記入例 = ArrangeSample("KizamuDataSampleWithoutIsArchived.xlsx");

        var 取り込み = () => ExcelTimeRecordImporter.Import(記入例);

        var エラー = 取り込み.Should().Throw<TableMappingException>();
        エラー.Which.TableName.Should().Be("Projects");
        エラー.Which.ColumnName.Should().Be("アーカイブ済み");
    }

    /// <summary>
    /// 先頭の明細が正しくても、次の明細の開始日時を変換できない場合は取り込み全体が失敗することを確認します。
    /// </summary>
    [Fact]
    public void 正しい明細の次に開始日時を変換できない明細があるExcelは取り込み全体がエラーになります()
    {
        using var 記入例 = ArrangeFor正しい明細の次に開始日時を変換できない明細があるExcelは取り込み全体がエラーになります("不明");

        var 取り込み = () => ExcelTimeRecordImporter.Import(記入例);

        var エラー = 取り込み.Should().Throw<TableMappingException>();
        エラー.Which.TableName.Should().Be("TimeRecords");
        エラー.Which.ColumnName.Should().Be("開始日時");
        エラー.Which.SourceValue.Should().Be("不明");
    }

    /// <summary>
    /// 記入例の先頭の明細を残し、2件目の開始日時だけを文字列に書き換えます。
    /// </summary>
    /// <param name="開始日時">日時に変換できない文字列。</param>
    /// <returns>正常な明細と不正な明細がこの順に入ったブック。</returns>
    static MemoryStream ArrangeFor正しい明細の次に開始日時を変換できない明細があるExcelは取り込み全体がエラーになります(string 開始日時)
    {
        using var 記入例 = ArrangeSample();
        using var ブック = KizamuDataBook.Open(記入例);
        ブック.TimeRecords.Rows.ElementAt(1)["開始日時"].Value = 開始日時;
        return ArrangeImportStream(ブック);
    }

    /// <summary>
    /// 空の標準 Excel ひな型からは作業記録が生成されないことを確認します。
    /// </summary>
    [Fact]
    public void 空の標準Excelひな型を取り込むと作業記録は0件です()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();

        ExcelTimeRecordImporter.Import(標準ひな型).TimeRecords.Should().BeEmpty();
    }

    /// <summary>
    /// Excel テーブルがなく、通常のセルに「開始日時」「終了日時」の見出しと日時がある場合を確認します。
    /// </summary>
    [Fact]
    public void 通常のセルだけに日時の見出しと値があるExcelを取り込むと作業記録は0件です()
    {
        using var テーブルのないブック = ArrangeSample("TimeRecordsInPlainCells.xlsx");

        ExcelTimeRecordImporter.Import(テーブルのないブック).TimeRecords.Should().BeEmpty();
    }

    /// <summary>
    /// 作業記録表を取得できない場合も、プロジェクト表を独立して読み取れることを確認します。
    /// </summary>
    [Fact]
    public void 作業記録表がないExcelを取り込んでもプロジェクト表の登録プロジェクトを読み取れます()
    {
        using var 記入例 = ArrangeSample("KizamuDataWithoutTimeRecords.xlsx");

        var 登録プロジェクト = ExcelTimeRecordImporter.Import(記入例).Projects;

        登録プロジェクト.Select(it => it.Name).Should().Equal("調査");
    }

    /// <summary>
    /// プロジェクト表を省いた場合も、所属先を指定していない作業記録を読み取れることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表がないExcelを取り込むと登録プロジェクトは0件で所属なしの作業記録を読み取れます()
    {
        using var 記入例 = ArrangeForプロジェクト表がないExcelを取り込むと登録プロジェクトは0件で所属なしの作業記録を読み取れます();

        var 取り込み結果 = ExcelTimeRecordImporter.Import(記入例);

        取り込み結果.Projects.Should().BeEmpty();
        取り込み結果.TimeRecords.Should().ContainSingle().Which.Project.Should().BeNull();
    }

    /// <summary>
    /// プロジェクト表がないひな型の作業記録表に開始日時だけを記入します。
    /// </summary>
    /// <returns>所属先のない作業記録が1件入ったブック。</returns>
    static MemoryStream ArrangeForプロジェクト表がないExcelを取り込むと登録プロジェクトは0件で所属なしの作業記録を読み取れます()
    {
        using var ひな型 = ArrangeSample("CustomTimeRecordTemplateWithoutProjects.xlsx");
        using var ブック = KizamuDataBook.Open(ひな型, allowMissingTargets: true);
        ブック.Replace(new() { TimeRecords = [new() { StartedAt = new(2026, 11, 30, 9, 15, 20) }] });
        return ArrangeImportStream(ブック);
    }

    /// <summary>
    /// 開始日時が空欄で終了日時が入力された行は作業記録として取り込まないことを確認します。
    /// </summary>
    [Fact]
    public void 開始日時が空欄で終了日時が入力された行は取り込みません()
    {
        using var ひな型 = ArrangeFor開始日時が空欄で終了日時が入力された行は取り込みません();

        ExcelTimeRecordImporter.Import(ひな型).TimeRecords.Should().BeEmpty();
    }

    /// <summary>
    /// 標準ひな型の開始日時を空欄のまま終了日時を入力します。
    /// </summary>
    static MemoryStream ArrangeFor開始日時が空欄で終了日時が入力された行は取り込みません()
    {
        using var 元ひな型 = ArrangeStandardTemplate();
        using var ブック = Workbook.Open(元ひな型);
        ブック.Tables["TimeRecords"].Rows.Single()["終了日時"].Value = new DateTime(2026, 11, 30, 10, 45, 31);
        return ArrangeImportStream(ブック);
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

        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(編集済みの記入例).TimeRecords.Single(it => it.StartedAt == 最初の開始日時);

        取り込んだ記録.EndedAt.Should().Be(変更後の終了日時);
    }

    /// <summary>
    /// 記入例の最初の作業記録の終了日時を、Excel で 11:15:20 に変更して保存したファイルを開きます。
    /// </summary>
    static FileStream ArrangeForExcelで終了日時を変更してから取り込むと変更後の日時になります()
        => ArrangeSample("KizamuDataSampleWithEditedEndedAt.xlsx");

    /// <summary>
    /// 同じファイル内の完了済み明細は、日時と所属が一致しても行ごとに別の記録になることを確認します。
    /// </summary>
    [Fact]
    public void 開始日時と終了日時と所属が同じExcelの明細2行を取り込むとIDの異なる作業記録2件になります()
    {
        using var 記入例 = ArrangeFor開始日時と終了日時と所属が同じExcelの明細2行を取り込むとIDの異なる作業記録2件になります();

        var 取り込み結果 = ExcelTimeRecordImporter.Import(記入例);

        var 資料作成 = 取り込み結果.Projects.Single(it => it.Name == "資料作成");
        取り込み結果.TimeRecords.Select(it => it.Id).Should().HaveCount(2).And.OnlyHaveUniqueItems();
        取り込み結果.TimeRecords.Should().AllSatisfy(it =>
        {
            it.StartedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
            it.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
            it.Project.Should().BeSameAs(資料作成);
        });
    }

    /// <summary>
    /// 記入例の作業記録表を、先頭の完了済み明細を2行並べた表に置き換えます。
    /// </summary>
    /// <returns>同じプロジェクトに属する同内容の明細が2行入ったブック。</returns>
    static MemoryStream ArrangeFor開始日時と終了日時と所属が同じExcelの明細2行を取り込むとIDの異なる作業記録2件になります()
    {
        using var 記入例 = ArrangeSample();
        using var ブック = KizamuDataBook.Open(記入例);
        var データ = ブック.Read();
        var 完了済み明細 = データ.TimeRecords.First();
        データ.TimeRecords = [完了済み明細, 完了済み明細];
        ブック.Replace(データ);
        return ArrangeImportStream(ブック);
    }

    /// <summary>
    /// プロジェクト番号を数値のセルで記入しても、所属先が読み取れることを確認します。
    /// </summary>
    [Fact]
    public void 番号を数値で記入したExcelを取り込むと所属先のプロジェクトが読み取れます()
    {
        using var ブック = ArrangeSample("KizamuDataWithNumericProjectNumbers.xlsx");

        var 記録 = ExcelTimeRecordImporter.Import(ブック).TimeRecords.First();

        (記録.Project?.Name).Should().Be("調査");
    }

    /// <summary>
    /// プロジェクト表に空の行が複数あっても、作業記録を取り込めることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表に空の行が2行あるExcelからも作業記録を取り込めます()
    {
        using var 空行のあるブック = ArrangeSample("KizamuDataWithBlankProjectRows.xlsx");

        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(空行のあるブック).TimeRecords;

        取り込んだ記録.Should().ContainSingle(
            it => it.StartedAt == new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
    }

    /// <summary>
    /// 作業記録の行のプロジェクト番号と名前が別のプロジェクトを指すファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクトの番号と名前が食い違う行を含むExcelを取り込むと取り込みのエラーになります()
    {
        using var ブック = ArrangeSample("KizamuDataWithProjectNumberNameMismatch.xlsx");

        var 取り込み = () => ExcelTimeRecordImporter.Import(ブック);

        取り込み.Should().Throw<InvalidDataException>().WithMessage("*作業記録表*「1」*「調査」*「資料作成」*");
    }

    /// <summary>
    /// 作業記録の行がプロジェクト表にない番号を指定するファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表にない番号を指定した行を含むExcelを取り込むと取り込みのエラーになります()
    {
        using var ブック = ArrangeSample("KizamuDataWithUnknownProjectNumber.xlsx");

        var 取り込み = () => ExcelTimeRecordImporter.Import(ブック);

        取り込み.Should().Throw<InvalidDataException>().WithMessage("*作業記録表*「9」*プロジェクト表にありません*");
    }

    /// <summary>
    /// 作業記録の行がプロジェクト名だけを指定するファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト番号が空欄で名前がある行を含むExcelを取り込むと取り込みのエラーになります()
    {
        using var ブック = ArrangeSample("KizamuDataWithProjectNameWithoutNumber.xlsx");

        var 取り込み = () => ExcelTimeRecordImporter.Import(ブック);

        取り込み.Should().Throw<InvalidDataException>().WithMessage("*作業記録表*番号*空欄*「調査」*");
    }

    /// <summary>
    /// プロジェクト表で番号が重複するファイルは、取り込みのエラーになることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表の番号が重複したExcelを取り込むと取り込みのエラーになります()
    {
        using var ブック = ArrangeSample("KizamuDataWithDuplicateProjectNumbers.xlsx");

        var 取り込み = () => ExcelTimeRecordImporter.Import(ブック);

        取り込み.Should().Throw<InvalidDataException>().WithMessage("*プロジェクト表*「1」*重複*");
    }

    /// <summary>
    /// 番号と名前のあるプロジェクト行では、アーカイブ済み欄の空欄を FALSE として取り込めないことを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表のアーカイブ済み欄だけが空欄のExcelを取り込むと取り込みのエラーになります()
    {
        using var ブック =
            ArrangeBookWithProjects(
                [new() { Number = 1, Name = "調査", IsArchived = null }]);

        var 取り込み = () => ExcelTimeRecordImporter.Import(ブック);

        取り込み.Should().Throw<InvalidDataException>();
    }

    /// <summary>
    /// 同じ行で番号の重複とアーカイブ済み欄の空欄が見つかった場合の通知を確認します。
    /// </summary>
    [Fact(Skip = "[取り込みファイルの検証 19] 番号の重複とアーカイブ済み欄の空欄のどちらを先に通知するかを決め、期待値に反映したら解除します。")]
    public void プロジェクト番号が重複した行のアーカイブ済み欄も空欄のExcelを取り込むと入力エラーを通知します()
    {
        using var ブック =
            ArrangeBookWithProjects(
                [
                    new() { Number = 1, Name = "調査", IsArchived = null },
                    new() { Number = 1, Name = "資料作成", IsArchived = false },
                ]);

        var 取り込み = () => ExcelTimeRecordImporter.Import(ブック);

        取り込み.Should().Throw<InvalidDataException>().Which.Message.Should().MatchRegex("重複|空欄");
    }

    /// <summary>
    /// 標準ひな型のプロジェクト表に指定した行を記入します。
    /// </summary>
    /// <param name="rows">取り込むプロジェクトの明細。</param>
    /// <returns>指定したプロジェクトを記入した取り込み用のブック。</returns>
    static MemoryStream ArrangeBookWithProjects(ProjectRow[] rows)
    {
        using var ひな型 = ArrangeStandardTemplate();
        using var ブック = KizamuDataBook.Open(ひな型);
        ブック.Replace(new() { Projects = rows });
        return ArrangeImportStream(ブック);
    }

    /// <summary>
    /// 製品が配布する標準 Excel ひな型を読み取り用に開きます。
    /// </summary>
    static FileStream ArrangeStandardTemplate()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));

    /// <summary>
    /// 編集したブックをメモリに保存し、取り込み用に先頭へ戻します。
    /// </summary>
    /// <param name="book">取り込みの入力にするブック。</param>
    /// <returns>呼び出し側で破棄する読み取り用のストリーム。</returns>
    static MemoryStream ArrangeImportStream(Workbook book)
    {
        var stream = new MemoryStream();
        book.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    /// <summary>
    /// テストデータの Excel ブックを開きます。
    /// </summary>
    /// <param name="fileName">開くファイルの名前。省略すると記入例を開きます。</param>
    static FileStream ArrangeSample(string fileName = "KizamuDataSample.xlsx")
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", fileName));
}
