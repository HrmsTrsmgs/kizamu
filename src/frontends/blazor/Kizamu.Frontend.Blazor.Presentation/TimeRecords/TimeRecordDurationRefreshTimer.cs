namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録中の作業時間を表示し直すタイミングを通知します。</summary>
/// <param name="clock">更新間隔を計る時計。</param>
/// <param name="refresh">作業時間の表示を更新する処理。</param>
public sealed class TimeRecordDurationRefreshTimer(TimeProvider clock, Action refresh) : IDisposable
{
    /// <summary>経過時間の最初の再表示までの時間と、その後の更新周期です。</summary>
    static readonly TimeSpan interval = TimeSpan.FromSeconds(1);
    /// <summary>記録中の再表示を通知するタイマー。再設定時は以前の定期通知を停止します。</summary>
    ITimer? timer;

    /// <summary>以前の定期更新を停止し、記録中であれば一秒後から一秒ごとに更新します。</summary>
    /// <param name="isRecording">作業記録が記録中かどうか。</param>
    public void ScheduleRefresh(bool isRecording)
    {
        timer?.Dispose();
        timer = null;
        if (isRecording)
        {
            timer = clock.CreateTimer(_ => refresh(), null, interval, interval);
        }
    }

    /// <summary>作業時間の定期更新を停止します。</summary>
    public void Dispose() => timer?.Dispose();
}
