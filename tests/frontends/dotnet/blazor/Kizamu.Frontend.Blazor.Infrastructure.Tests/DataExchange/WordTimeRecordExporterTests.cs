using System.Globalization;
using AwesomeAssertions;
using Kizamu.DataExchange.Templates;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Marimo.DocumentAsData;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// 利用者が選んだ Word ひな型への作業記録の出力を検証します。
/// </summary>
public sealed class WordTimeRecordExporterTests : IDisposable
{
    /// <summary>ひな型に書き込む作業記録の開始日時です。</summary>
    readonly DateTimeOffset 開始日時 = new(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9));

    /// <summary>ひな型を使った出力を読み戻すためのストリームです。</summary>
    readonly MemoryStream 出力;

    /// <summary>
    /// 各テストに出力先を用意します。
    /// </summary>
    public WordTimeRecordExporterTests() => 出力 = new();

    /// <summary>
    /// 所属先のプロジェクト名が標準ひな型のプロジェクト表に出力されることを確認します。
    /// </summary>
    [Fact(Skip = "[プロジェクト付き作業記録の入出力 3] MVP後。標準Wordひな型のプロジェクト表への名前の出力に着手するときに解除します。")]
    public void 標準Wordひな型にプロジェクト付きの作業記録を出力するとプロジェクト表に所属先の名前が入ります()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        const string プロジェクト名 = "調査";
        var 作業記録 =
            ArrangeFor標準Wordひな型にプロジェクト付きの作業記録を出力するとプロジェクト表に所属先の名前が入ります(プロジェクト名);

        WordTimeRecordExporter.Export([作業記録], template: 標準ひな型, destination: 出力);

        using var 文書 = OpenExportedDocument();
        文書.Projects.Select(it => it.Name).Should().Contain(プロジェクト名);
    }

    /// <summary>
    /// 指定した名前のプロジェクトに属する記録中の作業記録を用意します。
    /// </summary>
    TimeRecord ArrangeFor標準Wordひな型にプロジェクト付きの作業記録を出力するとプロジェクト表に所属先の名前が入ります(
        string projectName)
        => new(Guid.NewGuid(), 開始日時, endedAt: null, project: new(projectName));

    /// <summary>
    /// 指定したひな型の固定見出しが残り、記録中の明細にオフセット付きの開始日時が入り、終了日時が空欄になることを確認します。
    /// </summary>
    [Fact]
    public void 指定したWordひな型に記録中の作業を出力すると見出しとオフセット付きの開始日時が入り終了日時は空欄です()
    {
        using var 指定したひな型 = ArrangeTemplate();

        WordTimeRecordExporter.Export([TimeRecord.Start(開始日時)], template: 指定したひな型, destination: 出力);

        using var 文書 = OpenExportedDocument();
        var 記録中の明細 = 文書.TimeRecords.Should().ContainSingle().Which;
        ReadTimestamp(記録中の明細.StartedAt).Should().BeExactly(開始日時);
        記録中の明細.EndedAt.Should().BeEmpty();
        文書.ContentControls["ReportTitle"].Text.Should().Be("開発チームの作業日報");
    }

    /// <summary>
    /// 指定したひな型に出力した明細から、終了済みの作業記録の終了日時をオフセット付きで読み戻せることを確認します。
    /// </summary>
    [Fact]
    public void 利用者が指定したWordひな型に終了済みの作業記録を出力するとオフセット付きの終了日時が入ります()
    {
        using var 指定したひな型 = ArrangeTemplate();
        var 終了日時 = 開始日時.AddHours(1);

        WordTimeRecordExporter.Export([TimeRecord.Start(開始日時).End(終了日時)], template: 指定したひな型, destination: 出力);

        using var 文書 = OpenExportedDocument();
        var 終了日時の表記 = 文書.TimeRecords.Should().ContainSingle().Which.EndedAt;
        ReadTimestamp(終了日時の表記).Should().BeExactly(終了日時);
    }

    /// <summary>
    /// 1明細のひな型から記録ごとに明細が作られ、開始日時と終了日時の組をオフセット付きで読み戻せることを確認します。
    /// </summary>
    [Fact]
    public void 指定した1明細のWordひな型に終了済みの作業記録2件を出力すると日時の組がオフセット付きで別々の明細に入ります()
    {
        using var 指定したひな型 = ArrangeTemplate();
        var 最初の日時 = new { 開始 = 開始日時, 終了 = 開始日時.AddHours(1) };
        var 次の開始日時 = new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.FromHours(-4));
        var 次の日時 = new { 開始 = 次の開始日時, 終了 = 次の開始日時.AddHours(2) };

        WordTimeRecordExporter.Export(
            [
                TimeRecord.Start(最初の日時.開始).End(最初の日時.終了),
                TimeRecord.Start(次の日時.開始).End(次の日時.終了),
            ],
            template: 指定したひな型,
            destination: 出力);

        using var 文書 = OpenExportedDocument();
        var 日時の組 =
            from 明細 in 文書.TimeRecords
            select new { 開始 = ReadTimestamp(明細.StartedAt), 終了 = ReadTimestamp(明細.EndedAt) };
        日時の組.Should().BeEquivalentTo(
            [最初の日時, 次の日時],
            options => options.Using<DateTimeOffset>(it => it.Subject.Should().BeExactly(it.Expectation))
                .WhenTypeIs<DateTimeOffset>());
    }

    /// <summary>
    /// 終了日時欄を省いたひな型では、終了済みの記録でも開始日時だけをオフセット付きで読み戻せることを確認します。
    /// </summary>
    [Fact]
    public void 終了日時欄を削除したWordひな型に終了済みの記録を出力するとオフセット付きの開始日時だけが入ります()
    {
        using var 終了日時欄を削除したひな型 = ArrangeTemplate("CustomTimeRecordTemplateWithoutEndedAt.docx");
        var 終了日時 = 開始日時.AddHours(1);

        WordTimeRecordExporter.Export(
            [TimeRecord.Start(開始日時).End(終了日時)],
            template: 終了日時欄を削除したひな型,
            destination: 出力);

        出力.Position = 0;
        using var 文書 = Document.Open(出力);
        var 明細 = 文書.RepeatingSections["TimeRecords"].Items.Should().ContainSingle().Which;
        明細.ContentControls.Select(it => it.Tag).Should().Equal("StartedAt");
        ReadTimestamp(明細.ContentControls["StartedAt"].Text).Should().BeExactly(開始日時);
    }

    /// <summary>
    /// UTC の開始時点が、標準 Word ひな型に日本時間のオフセットと現地日時で出力されることを確認します。
    /// </summary>
    [Fact(Skip = "[日本時間での入出力 1] MVP後。標準Wordの日時も日本時間のオフセット +09:00 に揃えて出力する仕様が決まったら解除します。")]
    public void UTCで開始した作業記録を標準Wordひな型に出力すると開始日時が日本時間で入ります()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var UTCの開始日時 = new DateTimeOffset(2026, 11, 30, 16, 30, 0, TimeSpan.Zero);

        WordTimeRecordExporter.Export([TimeRecord.Start(UTCの開始日時)], template: 標準ひな型, destination: 出力);

        using var 文書 = OpenExportedDocument();
        ReadTimestamp(文書.TimeRecords.First().StartedAt)
            .Should().BeExactly(new DateTimeOffset(2026, 12, 1, 1, 30, 0, TimeSpan.FromHours(9)));
    }

    /// <summary>
    /// テストで使用した出力のストリームを閉じます。
    /// </summary>
    public void Dispose() => 出力.Dispose();

    /// <summary>
    /// 書き込まれた出力を先頭から Word 文書として開きます。
    /// </summary>
    KizamuDataDocument OpenExportedDocument()
    {
        出力.Position = 0;
        return KizamuDataDocument.Open(出力);
    }

    /// <summary>
    /// 明細の日時表記を、元のオフセットを保って読み戻します。
    /// </summary>
    static DateTimeOffset ReadTimestamp(string value)
    {
        var 日時を読み取れた =
            DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var 日時);
        日時を読み取れた.Should().BeTrue("出力された日時は読み戻せる必要があるため");
        return 日時;
    }

    /// <summary>
    /// 製品が配布する標準 Word ひな型を読み取り用に開きます。
    /// </summary>
    static FileStream ArrangeStandardTemplate()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.docx"));

    /// <summary>
    /// テスト用の Word ひな型を開きます。指定がなければ開始日時欄と終了日時欄を持つひな型を使用します。
    /// </summary>
    static FileStream ArrangeTemplate(string fileName = "CustomTimeRecordTemplate.docx")
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", fileName));
}
