namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>作業記録の識別子と開始・終了時刻をSQLiteの一行に対応付けます。</summary>
/// <param name="id">作業記録の識別子。</param>
/// <param name="startedAt">記録を開始した時刻。</param>
/// <param name="endedAt">記録を終了した時刻。未終了のときはnull。</param>
internal sealed class StoredTimeRecord(
    Guid id,
    DateTimeOffset startedAt,
    DateTimeOffset? endedAt)
{
    /// <summary>識別子と開始時刻が既定値で終了時刻が未設定の記録を作成します。保存済みデータの復元用です。</summary>
    StoredTimeRecord() : this(Guid.Empty, default, null) { }

    /// <summary>作業記録を一意に識別する主キーを取得します。</summary>
    public Guid Id { get; } = id;

    /// <summary>記録を開始した時刻を取得します。</summary>
    public DateTimeOffset StartedAt { get; } = startedAt;

    /// <summary>記録を終了した時刻を取得します。未終了のときはnullです。</summary>
    public DateTimeOffset? EndedAt { get; } = endedAt;
}
