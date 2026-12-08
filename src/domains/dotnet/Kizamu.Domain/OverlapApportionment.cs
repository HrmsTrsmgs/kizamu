namespace Kizamu.Domain;

/// <summary>選択した重複時間帯における参加作業記録への配分指定を表します。</summary>
/// <remarks>MVP後の配分指定を検証するSkipテスト用の仮宣言であり、まだ実装されていません。</remarks>
public sealed class OverlapApportionment
{
    /// <summary>指定する時間帯と、その時間帯に参加する記録の口数を受け取ります。</summary>
    /// <param name="startedAt">配分を指定する時間帯の開始時刻。</param>
    /// <param name="endedAt">配分を指定する時間帯の終了時刻。</param>
    /// <param name="shares">参加する作業記録の識別子と、その記録に指定する口数の対応。</param>
    /// <exception cref="NotImplementedException">配分指定を実装するまでは常にスローされます。</exception>
    public OverlapApportionment(
        DateTimeOffset startedAt,
        DateTimeOffset endedAt,
        IReadOnlyDictionary<Guid, int> shares) =>
        throw new NotImplementedException();

    /// <summary>配分を指定した時間帯の開始時刻を取得します。</summary>
    public DateTimeOffset StartedAt => throw new NotImplementedException();

    /// <summary>配分を指定した時間帯の終了時刻を取得します。</summary>
    public DateTimeOffset EndedAt => throw new NotImplementedException();

    /// <summary>参加する作業記録の識別子ごとに指定された口数を取得します。</summary>
    public IReadOnlyDictionary<Guid, int> Shares => throw new NotImplementedException();
}
