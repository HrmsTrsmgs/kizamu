namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>作業記録の識別子・開始・終了時刻・利用者・所属プロジェクトをSQLiteの一行に対応付けます。</summary>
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

    /// <summary>SQLiteが生成する保存行の主キーです。</summary>
    public long Sequence { get; private set; }

    /// <summary>作業記録を一意に識別する識別子を取得します。</summary>
    public Guid Id { get; init; } = id;

    /// <summary>記録を開始した時刻を取得します。</summary>
    public DateTimeOffset StartedAt { get; init; } = startedAt;

    /// <summary>記録を終了した時刻を取得します。未終了のときはnullです。</summary>
    public DateTimeOffset? EndedAt { get; init; } = endedAt;

    /// <summary>作業記録の利用者IDを取得します。利用者が関連付けられていないときはnullです。</summary>
    public string? UserId { get; init; }

    /// <summary>作業記録が属するプロジェクトの識別子を取得します。所属先がないときはnullです。</summary>
    public string? ProjectId { get; init; }

    /// <summary>作業記録が属するプロジェクトの名前を取得します。所属先がないときはnullです。プロジェクトの復元に名前が必要なため保持します。</summary>
    public string? ProjectName { get; init; }
}
