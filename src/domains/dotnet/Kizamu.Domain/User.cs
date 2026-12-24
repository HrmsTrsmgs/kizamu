namespace Kizamu.Domain;

/// <summary>作業時間を記録する利用者を表します。</summary>
/// <param name="Id">利用者の識別子。</param>
public sealed partial record User(string Id)
{
    /// <summary>本人が登録したプロジェクトを保持します。</summary>
    readonly List<Project> projects = [];

    /// <summary>本人が登録したプロジェクトの一覧を取得します。</summary>
    public IReadOnlyList<Project> Projects => projects;

    /// <summary>指定された名前のプロジェクトを本人に登録します。</summary>
    /// <param name="name">登録するプロジェクトの名前。</param>
    /// <returns>識別子を持つ登録済みプロジェクト。</returns>
    public Project RegisterProject(string name)
    {
        var project = new Project(name, Guid.NewGuid().ToString());
        projects.Add(project);
        return project;
    }

    /// <summary>本人の作業記録。</summary>
    readonly List<TimeRecord> records = [];

    /// <summary>本人の作業記録を取得します。</summary>
    /// <returns>本人の作業記録の一覧。</returns>
    public IReadOnlyList<TimeRecord> TimeRecords() => records;

    /// <summary>本人の作業記録を開始します。</summary>
    /// <param name="at">開始時刻。</param>
    /// <param name="project">本人の所属先。未指定の場合は null。</param>
    /// <returns>開始した作業記録。</returns>
    public TimeRecord StartRecording(DateTimeOffset at, Project? project = null)
    {
        if (project is not null && !projects.Contains(project))
            throw new ProjectNotOwnedException();

        var record = new TimeRecord(Guid.NewGuid(), at, null, project);
        records.Add(record);
        return record;
    }

    /// <summary>本人の作業記録を終了します。</summary>
    /// <param name="record">本人の終了対象の記録。</param>
    /// <param name="at">終了時刻。</param>
    /// <returns>終了した作業記録。</returns>
    /// <exception cref="RecordNotOwnedException">記録が本人に属していません。</exception>
    public TimeRecord EndRecording(TimeRecord record, DateTimeOffset at)
    {
        var index = IndexOfOwnRecord(record);
        var ended = record.End(at);
        records[index] = ended;
        return ended;
    }

    /// <summary>本人の作業記録の一覧内の位置を取得します。</summary>
    /// <param name="record">位置を調べる作業記録。値が等しい記録を一覧から探します。</param>
    /// <returns>一致する最初の記録の位置。</returns>
    /// <exception cref="RecordNotOwnedException">記録が本人の一覧にありません。</exception>
    int IndexOfOwnRecord(TimeRecord record)
    {
        var index = records.IndexOf(record);
        if (index == -1)
            throw new RecordNotOwnedException();

        return index;
    }

    /// <summary>登録内容にかかわらず識別子で利用者を比較します。</summary>
    /// <param name="other">比較する利用者。</param>
    /// <returns>識別子が等しい場合は true。</returns>
    public bool Equals(User? other) => other is not null && Id == other.Id;

    /// <summary>利用者の識別子に基づくハッシュコードを取得します。</summary>
    /// <returns>識別子のハッシュコード。</returns>
    public override int GetHashCode() => Id.GetHashCode();
}

/// <summary>利用者が所有しないプロジェクトを操作の対象に指定したことを示します。</summary>
public sealed class ProjectNotOwnedException : Exception;

/// <summary>利用者が所有しない作業記録を操作の対象に指定したことを示します。</summary>
public sealed class RecordNotOwnedException : Exception;

/// <summary>利用者が直近に削除した記録ではないため元に戻せないことを示します。</summary>
public sealed class RecordNotRestorableException : Exception;

/// <summary>本人の一覧に、削除した記録と時間が重なる同じプロジェクトの記録が残っているため、削除した記録を元に戻せないことを示します。</summary>
public sealed class RecordOverlapException : Exception;
