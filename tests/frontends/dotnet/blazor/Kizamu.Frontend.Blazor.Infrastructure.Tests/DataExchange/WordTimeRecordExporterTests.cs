using System.Globalization;
using AwesomeAssertions;
using Kizamu.DataExchange.Templates;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// 利用者が選んだ Word ひな型への作業記録の出力を検証します。
/// </summary>
public sealed class WordTimeRecordExporterTests
{
    /// <summary>
    /// 指定したひな型の固定見出しが残り、同じ文書の明細にオフセット付きの開始日時が入ることを確認します。
    /// </summary>
    [Fact]
    public void 利用者が指定したWordひな型に本人の作業記録を出力すると指定した見出しとオフセット付きの開始日時が入ります()
    {
        var 開始日時 = new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9));
        var 入出力 =
            ArrangeFor利用者が指定したWordひな型に本人の作業記録を出力すると指定した見出しとオフセット付きの開始日時が入ります();
        using var 指定したひな型 = 入出力.ひな型;
        using var 出力 = 入出力.出力先;

        WordTimeRecordExporter.Export([TimeRecord.Start(開始日時)], template: 指定したひな型, destination: 出力);

        出力.Position = 0;
        using var 文書 = KizamuDataDocument.Open(出力);

        var 開始日時の表記 = 文書.TimeRecords.Should().ContainSingle().Which.StartedAt;
        var 日時を読み取れた =
            DateTimeOffset.TryParse(
                開始日時の表記, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var 読み戻した開始日時);
        日時を読み取れた.Should().BeTrue("出力された開始日時は読み戻せる必要があるため");
        読み戻した開始日時.Should().BeExactly(開始日時);
        文書.ContentControls["ReportTitle"].Text.Should().Be("開発チームの作業日報");
    }

    /// <summary>
    /// 標準ひな型の固定見出しを利用者が差し替えた文書と、出力先のストリームを用意します。
    /// </summary>
    /// <returns>呼び出し側で破棄するひな型と出力先のストリーム。</returns>
    static (FileStream ひな型, MemoryStream 出力先)
        ArrangeFor利用者が指定したWordひな型に本人の作業記録を出力すると指定した見出しとオフセット付きの開始日時が入ります()
        => (
            File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "CustomTimeRecordTemplate.docx")),
            new MemoryStream());
}
