using System.Globalization;
using AwesomeAssertions;
using Kizamu.DataExchange.Templates;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// 利用者が選んだ Word ひな型への作業記録の出力を検証します。
/// </summary>
public sealed class WordTimeRecordExporterTests : IDisposable
{
    /// <summary>ひな型に書き込む作業記録の開始日時です。</summary>
    readonly DateTimeOffset 開始日時 = new(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9));

    /// <summary>利用者が固定見出しを差し替えたひな型です。</summary>
    readonly FileStream 指定したひな型;

    /// <summary>ひな型を使った出力を読み戻すためのストリームです。</summary>
    readonly MemoryStream 出力;

    /// <summary>
    /// 各テストにひな型と出力先を用意します。
    /// </summary>
    public WordTimeRecordExporterTests()
    {
        出力 = new();
        指定したひな型 =
            File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "CustomTimeRecordTemplate.docx"));
    }

    /// <summary>
    /// 指定したひな型の固定見出しが残り、記録中の明細にオフセット付きの開始日時が入り、終了日時が空欄になることを確認します。
    /// </summary>
    [Fact]
    public void 指定したWordひな型に記録中の作業を出力すると見出しとオフセット付きの開始日時が入り終了日時は空欄です()
    {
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
        var 終了日時 = 開始日時.AddHours(1);
        WordTimeRecordExporter.Export([TimeRecord.Start(開始日時).End(終了日時)], template: 指定したひな型, destination: 出力);

        using var 文書 = OpenExportedDocument();
        var 終了日時の表記 = 文書.TimeRecords.Should().ContainSingle().Which.EndedAt;
        ReadTimestamp(終了日時の表記).Should().BeExactly(終了日時);
    }

    /// <summary>
    /// テストで使用したひな型と出力のストリームを閉じます。
    /// </summary>
    public void Dispose()
    {
        出力.Dispose();
        指定したひな型.Dispose();
    }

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
}
