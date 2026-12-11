using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Client.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>時刻をHTMLのdatetime属性へ変換するときの形式と精度を検証します。</summary>
public sealed class HtmlDateTimeExtensionsTests
{
    /// <summary>開始・終了時刻を、元の日時点とオフセットを保つHTMLのミリ秒表記で返します。</summary>
    /// <param name="日時">変換元の日時点と UTC オフセットを含む入力文字列。</param>
    /// <param name="HTML表記">元の日時点とオフセットを保った、期待する HTML のミリ秒表記。</param>
    [Theory]
    [InlineData("2026-08-01T09:00:00Z", "2026-08-01T09:00:00.000+00:00")]
    [InlineData("2026-08-01T10:30:00Z", "2026-08-01T10:30:00.000+00:00")]
    [InlineData("2026-08-01T18:00:00.123+09:00", "2026-08-01T18:00:00.123+09:00")]
    public void 元の日時点とオフセットを保つHTML日時を返します(string 日時, string HTML表記)
    {
        var instant = DateTimeOffset.Parse(日時);

        var 変換したHTML日時 = instant.ToHtmlDateTimeAttribute();

        変換したHTML日時.Should().Be(HTML表記);
        DateTimeOffset.Parse(変換したHTML日時).Should().Be(instant);
    }

    /// <summary>秒や日付を繰り上げず小数秒の4桁目以降を切り捨てます。</summary>
    /// <param name="日時">秒や日付が繰り上がり得る精度の小数秒を含む入力日時。</param>
    /// <param name="HTML表記">小数秒をミリ秒まで切り捨てた期待結果。</param>
    [Theory]
    [InlineData("2026-08-01T23:59:59.9999999+09:00", "2026-08-01T23:59:59.999+09:00")]
    [InlineData("2026-08-02T00:00:59.9999999+09:00", "2026-08-02T00:00:59.999+09:00")]
    public void HTML日時は秒や日付を繰り上げず小数秒の4桁目以降を切り捨てます(string 日時, string HTML表記) =>
        DateTimeOffset.Parse(日時).ToHtmlDateTimeAttribute().Should().Be(HTML表記);
}
