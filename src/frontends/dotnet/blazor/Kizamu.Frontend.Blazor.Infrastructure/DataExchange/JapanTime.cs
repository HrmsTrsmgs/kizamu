namespace Kizamu.Frontend.Blazor.Infrastructure.DataExchange;

/// <summary>
/// オフセットを持たないファイル上の日時を解釈するときの、日本時間の定義です。
/// </summary>
static class JapanTime
{
    /// <summary>
    /// 協定世界時に対する日本時間の時差です。
    /// </summary>
    public static TimeSpan Offset { get; } = TimeSpan.FromHours(9);
}
