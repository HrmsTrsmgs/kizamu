using AwesomeAssertions;
using Kizamu.DataExchange.Templates;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Marimo.SpreadsheetAsData;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.DataExchange;

public sealed class StandardTemplateTests
{
    const string FirstStart = "2026-11-30 09:15:20 +09:00";
    const string FirstEnd = "2026-11-30 10:45:31 +09:00";
    const string SecondStart = "2026-11-30 13:00:00 +09:00";

    [Fact]
    public void Wordの標準ひな型には作業記録とプロジェクトの入力欄があり初期値は空です()
    {
        using var tested = KizamuDataDocument.Open(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.docx"));

        tested.TimeRecords.Should().NotBeEmpty().And.OnlyContain(it => it.StartedAt == "" && it.EndedAt == "");
        tested.Projects.Should().NotBeEmpty().And.OnlyContain(it => it.Name == "");
    }

    [Fact]
    public void Excelの標準ひな型には作業記録とプロジェクトの入力欄があり初期値は空です()
    {
        using var generatedBook = new KizamuDataBook();
        generatedBook.TimeRecords.Rows.Should().NotBeEmpty().And.OnlyContain(
            it => it["開始日時"].Value is BlankValue && it["終了日時"].Value is BlankValue);
        generatedBook.Projects.Rows.Should().NotBeEmpty().And.OnlyContain(
            it => it["プロジェクト名"].Value is BlankValue);
    }

    /// <summary>
    /// 配布用のひな型では、プロジェクトのアーカイブ状態を入力でき、未使用行には初期値が入っていないことを確認します。
    /// </summary>
    [Fact]
    public void 配布用の標準Excelひな型のプロジェクト表にはアーカイブ済み列があり未使用行は空欄です()
    {
        using var tested = KizamuDataBook.Open(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));

        var projects = tested.Projects;
        projects.Columns.Select(it => it.Name).Should().Contain("アーカイブ済み");
        projects.Rows.Should().NotBeEmpty().And.OnlyContain(it => it["アーカイブ済み"].Value is BlankValue);
    }

    [Fact]
    public void Wordの記入例から作業記録の開始日時と終了日時を明細ごとに読み取れます()
    {
        using var tested = KizamuDataDocument.Open(FilledSample("docx"));

        tested.TimeRecords.Select(it => (it.StartedAt, it.EndedAt)).Should().Equal((FirstStart, FirstEnd), (SecondStart, ""));
    }

    [Fact]
    public void Excelの記入例から作業記録の開始日時と終了日時を明細ごとに読み取れます()
    {
        using var tested = KizamuDataBook.Open(FilledSample("xlsx"));

        var firstRecord = tested.TimeRecords.First();
        firstRecord.StartedAt.Should().Be(new DateTime(2026, 11, 30, 9, 15, 20));
        firstRecord.EndedAt.Should().Be(new DateTime(2026, 11, 30, 10, 45, 31));

        tested.TimeRecords.Last().EndedAt.Should().BeNull();
        var secondRecord = tested.TimeRecords.Rows.Last();
        (secondRecord["開始日時"].Value as object).Should().Be(new DateTime(2026, 11, 30, 13, 0, 0));
        (secondRecord["終了日時"].Value as object).Should().BeOfType<BlankValue>();
        tested.TimeRecords.Rows.Should().HaveCount(2);
    }

    [Fact]
    public void Wordの記入例からプロジェクト名を明細ごとに読み取れます()
    {
        using var tested = KizamuDataDocument.Open(FilledSample("docx"));

        tested.Projects.Select(it => it.Name).Should().Equal("資料作成", "調査");
    }

    [Fact]
    public void Excelの記入例からプロジェクト名を明細ごとに読み取れます()
    {
        using var tested = KizamuDataBook.Open(FilledSample("xlsx"));

        tested.Projects.Select(it => it.Name).Should().Equal("資料作成", "調査");
    }

    static string FilledSample(string extension) =>
        Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", $"KizamuDataSample.{extension}");
}
