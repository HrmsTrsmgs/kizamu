namespace Kizamu.Domain;

/// <summary>記録の日時を扱うときに基準とする日本時間です。記録の日付は日本時間で区切ります。</summary>
public static class JapanTime
{
    /// <summary>日本時間の UTC からのオフセット。夏時間はなく、常に +09:00 です。</summary>
    public static readonly TimeSpan Offset = TimeSpan.FromHours(9);
}
