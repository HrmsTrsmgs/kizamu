namespace Kizamu.Domain;

/// <summary>選択した重複時間帯における参加作業記録への配分指定を表します。</summary>
/// <param name="startedAt">配分を指定する時間帯の開始時刻。</param>
/// <param name="endedAt">配分を指定する時間帯の終了時刻。</param>
/// <param name="shares">参加する作業記録の識別子と、その記録に指定する口数の対応。</param>
/// <remarks>選択した時間帯と参加する作業記録への口数を保持します。</remarks>
public sealed class OverlapApportionment(
    DateTimeOffset startedAt,
    DateTimeOffset endedAt,
    IReadOnlyDictionary<Guid, int> shares)
{
    /// <summary>配分を指定した時間帯の開始時刻を取得します。</summary>
    public DateTimeOffset StartedAt { get; } = startedAt;

    /// <summary>配分を指定した時間帯の終了時刻を取得します。</summary>
    public DateTimeOffset EndedAt { get; } = endedAt;

    /// <summary>参加する作業記録の識別子ごとに指定された口数を取得します。</summary>
    public IReadOnlyDictionary<Guid, int> Shares { get; } = shares;
}
