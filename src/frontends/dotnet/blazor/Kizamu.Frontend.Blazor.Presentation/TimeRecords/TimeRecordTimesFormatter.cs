using System.Globalization;
using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録の時刻と時間の長さを画面用の文字列に整えます。</summary>
public static class TimeRecordTimesFormatter
{
    /// <summary>記録の時刻を日本時間の年月日時分で表します。</summary>
    /// <param name="instant">表示する開始または終了時刻。元のオフセットにかかわらず日本時間に換算します。</param>
    /// <returns>年・月・日と 24 時間制の時・分を表す文字列。</returns>
    public static string FormatDateTime(DateTimeOffset instant) =>
        instant.ToOffset(TimeSpan.FromHours(9)).ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>終了済みの記録は終了時刻を、記録中だけ時計の現在時刻を使って作業時間を表示します。</summary>
    /// <param name="record">作業時間を表示する記録。</param>
    /// <param name="clock">記録中の作業時間を求める時計。</param>
    /// <returns>開始から終了または現在時刻までの時間と分の表示。</returns>
    public static string FormatDuration(TimeRecord record, TimeProvider clock) =>
        FormatDuration(record.DurationAt(record.EndedAt ?? clock.GetUtcNow()));

    /// <summary>時間の長さを通算の時間と分で表します。</summary>
    /// <param name="duration">表示する時間の長さ。経過時間や、重なりを按分した実質時間を指定します。</param>
    /// <returns>24 時間を超えても時間を通算し、分未満を省いた表示文字列。</returns>
    public static string FormatDuration(TimeSpan duration) => $"{(long)duration.TotalHours}時間{duration.Minutes}分";

    /// <summary>並行数の逆数を百分率に直し、四捨五入した整数の割合として表します。</summary>
    /// <param name="concurrentCount">同じ時間帯に進行していた記録の数。1以上。</param>
    /// <returns>並行数の逆数の百分率を四捨五入した整数に「%」を付けた文字列。単独なら「100%」、二件の並行なら「50%」。</returns>
    /// <remarks>実装前のテストをコンパイルするための仮宣言で、名前と形は未確定です。</remarks>
    /// <exception cref="NotImplementedException">実装するまでは常にスローされます。</exception>
    public static string FormatApportionedPercentage(int concurrentCount) => throw new NotImplementedException();
}
