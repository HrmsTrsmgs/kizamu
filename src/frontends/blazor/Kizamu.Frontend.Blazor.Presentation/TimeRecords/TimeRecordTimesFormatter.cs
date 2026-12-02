using System.Globalization;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録の時刻と経過時間を画面用の文字列に整えます。</summary>
public static class TimeRecordTimesFormatter
{
    /// <summary>記録の時刻を日本時間の年月日時分で表します。</summary>
    /// <param name="instant">表示する開始または終了時刻。元のオフセットにかかわらず日本時間に換算します。</param>
    /// <returns>年・月・日と 24 時間制の時・分を表す文字列。</returns>
    public static string FormatDateTime(DateTimeOffset instant) =>
        instant.ToOffset(TimeSpan.FromHours(9)).ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>経過時間を通算の時間と分で表します。</summary>
    /// <param name="elapsed">記録の開始から経過した時間。</param>
    /// <returns>24 時間を超えても時間を通算し、分未満を省いた表示文字列。</returns>
    public static string FormatDuration(TimeSpan elapsed) => $"{(long)elapsed.TotalHours}時間{elapsed.Minutes}分";
}
