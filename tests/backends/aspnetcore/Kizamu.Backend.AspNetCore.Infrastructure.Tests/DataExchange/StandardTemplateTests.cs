using AwesomeAssertions;
using Kizamu.DataExchange.Templates;
using Kizamu.DataExchange.Templates.Spreadsheets;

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
        using var tested = new KizamuDataBook();

        tested.TimeRecords.Should().NotBeEmpty().And.OnlyContain(it => it.StartedAt == "" && it.EndedAt == "");
        tested.Projects.Should().NotBeEmpty().And.OnlyContain(it => it.Name == "");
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

        tested.TimeRecords.Select(it => (it.StartedAt, it.EndedAt)).Should().Equal((FirstStart, FirstEnd), (SecondStart, ""));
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
