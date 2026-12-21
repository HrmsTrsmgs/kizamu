namespace Kizamu.Domain;

/// <summary>
/// 作業時間の記録を表します。
/// </summary>
public sealed record TimeRecord
{
    /// <summary>
    /// 既存の作業記録の識別子と時刻から状態を復元します。
    /// </summary>
    /// <param name="id">既存の作業記録の識別子。</param>
    /// <param name="startedAt">記録された開始時刻。</param>
    /// <param name="endedAt">記録された終了時刻。記録中の場合はnull。</param>
    public TimeRecord(Guid id, DateTimeOffset startedAt, DateTimeOffset? endedAt)
        : this(id, startedAt, endedAt, null)
    {
    }

    /// <summary>
    /// 指定したプロジェクトに属する既存の作業記録を復元します。
    /// </summary>
    /// <param name="id">既存の作業記録の識別子。</param>
    /// <param name="startedAt">記録された開始時刻。</param>
    /// <param name="endedAt">記録された終了時刻。記録中の場合はnull。</param>
    /// <param name="project">作業記録が属するプロジェクト。未指定の場合は <see langword="null"/>。</param>
    public TimeRecord(Guid id, DateTimeOffset startedAt, DateTimeOffset? endedAt, Project? project)
    {
        Id = id;
        StartedAt = startedAt;
        EndedAt = endedAt;
        Project = project;
    }

    /// <summary>
    /// 作業記録の識別子を取得します。
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// 作業記録を開始した時刻を取得します。
    /// </summary>
    public DateTimeOffset StartedAt { get; private init; }

    /// <summary>
    /// 終了時刻を取得します。記録中は <see langword="null"/> です。
    /// </summary>
    public DateTimeOffset? EndedAt { get; private init; }

    /// <summary>作業記録が属するプロジェクトを取得します。未指定の場合は <see langword="null"/> です。</summary>
    public Project? Project { get; private init; }

    /// <summary>元の記録を変えずに、識別子と時刻を保って指定した所属に変更した作業記録を返します。</summary>
    /// <param name="project">割り当てるプロジェクト。所属を解除する場合は <see langword="null"/>。</param>
    /// <returns>指定した所属を持つ作業記録。</returns>
    public TimeRecord AssignProject(Project? project) => this with { Project = project };

    /// <summary>元の記録を変えずに、識別子と所属を保って開始・終了時刻を修正した作業記録を返します。</summary>
    /// <param name="startedAt">修正後の開始時刻。</param>
    /// <param name="endedAt">修正後の終了時刻。</param>
    /// <returns>指定した開始・終了時刻を持つ作業記録。</returns>
    /// <exception cref="ArgumentException">終了時刻が開始時刻以前の場合。</exception>
    public TimeRecord CorrectTimes(DateTimeOffset startedAt, DateTimeOffset endedAt) =>
        startedAt >= endedAt
            ? throw new ArgumentException()
            : this with { StartedAt = startedAt, EndedAt = endedAt };

    /// <summary>進行中の記録について、元の記録を変えずに識別子と所属を保ち、開始時刻を修正した進行中の記録を返します。</summary>
    /// <param name="startedAt">修正後の開始時刻。</param>
    /// <returns>指定した開始時刻を持つ進行中の作業記録。</returns>
    /// <exception cref="TimeRecordAlreadyEndedException">すでに終了済みの場合。</exception>
    public TimeRecord CorrectStartTime(DateTimeOffset startedAt) =>
        IsRecording
            ? this with { StartedAt = startedAt }
            : throw new TimeRecordAlreadyEndedException();

    /// <summary>作業記録が記録中かどうかを取得します。</summary>
    public bool IsRecording => EndedAt is null;

    /// <summary>
    /// 指定した時刻に開始した作業記録を生成します。
    /// </summary>
    /// <param name="startedAt">作業記録を開始した時刻。</param>
    /// <returns>新しい識別子を持つ、プロジェクト未指定の記録中の作業記録。</returns>
    public static TimeRecord Start(DateTimeOffset startedAt) =>
        new(Guid.NewGuid(), startedAt, null);

    /// <summary>指定したプロジェクトに属し、指定した時刻に開始した作業記録を生成します。</summary>
    /// <param name="startedAt">作業記録を開始した時刻。</param>
    /// <param name="project">作業記録の所属先。</param>
    /// <returns>新しい識別子を持つ、指定したプロジェクトの記録中の作業記録。</returns>
    public static TimeRecord Start(DateTimeOffset startedAt, Project project) =>
        new(Guid.NewGuid(), startedAt, null, project);

    /// <summary>開始から終了までの経過時間を返します。記録中は指定した時刻までを計ります。</summary>
    /// <param name="asOf">記録中の経過時間を求める基準時刻。</param>
    /// <returns>作業記録の経過時間。</returns>
    public TimeSpan DurationAt(DateTimeOffset asOf) => (EndedAt ?? asOf) - StartedAt;

    /// <summary>
    /// 元の作業記録を保持し、指定した時刻で終了した記録を生成します。
    /// </summary>
    /// <param name="endedAt">作業記録を終了した時刻。</param>
    /// <returns>同じ識別子、開始時刻および所属を持つ終了済みの作業記録。</returns>
    /// <exception cref="TimeRecordAlreadyEndedException">すでに終了済みの場合。</exception>
    public TimeRecord End(DateTimeOffset endedAt) =>
        IsRecording
            ? this with { EndedAt = endedAt }
            : throw new TimeRecordAlreadyEndedException();
}

/// <summary>終了済みの作業記録に対して記録中専用の操作を試みたことを示します。</summary>
public sealed class TimeRecordAlreadyEndedException : Exception;
