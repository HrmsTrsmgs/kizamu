namespace Kizamu.Domain;

/// <summary>作業時間を記録する利用者を表します。</summary>
/// <param name="Id">利用者の識別子。</param>
public sealed record User(string Id)
{
    /// <summary>保存したプロジェクトと作業記録を持つ利用者を組み立てます。</summary>
    /// <param name="id">利用者の識別子。</param>
    /// <param name="projects">本人が登録したプロジェクト。</param>
    /// <param name="records">本人の一覧にある作業記録。</param>
    /// <param name="lastDeletedRecord">本人が直近に削除した作業記録。ない場合は null。未実装のため、現在は読み込まず無視します。</param>
    /// <remarks>直近に削除した記録は読み込まず、組み立てた利用者では <see cref="LastDeletedRecord"/> が null のままです。</remarks>
    public User(
        string id,
        IReadOnlyList<Project> projects,
        IReadOnlyList<TimeRecord> records,
        TimeRecord? lastDeletedRecord)
        : this(id)
    {
        this.projects.AddRange(projects);
        this.records.AddRange(records);
    }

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

    /// <summary>本人が直近に削除した作業記録を取得します。次の削除で置き換えられ、元に戻すと null に戻ります。未削除の場合も null です。</summary>
    public TimeRecord? LastDeletedRecord { get; private set; }

    /// <summary>本人の作業記録を取得します。</summary>
    /// <returns>本人の作業記録の一覧。</returns>
    public IReadOnlyList<TimeRecord> TimeRecords() => records;

    /// <summary>本人の作業記録を開始します。</summary>
    /// <param name="at">開始時刻。</param>
    /// <param name="project">本人の所属先。保存済みの識別子で照合するため、読み込み直して別のインスタンスになったものも指定できます。未指定の場合は null。</param>
    /// <returns>開始した作業記録。</returns>
    /// <exception cref="ProjectNotOwnedException">プロジェクトが本人に属していません。</exception>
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

    /// <summary>本人の作業記録を一覧から削除します。</summary>
    /// <param name="record">削除する本人の作業記録。記録中の記録も指定できます。</param>
    /// <remarks>本人の一覧にない記録を指定すると <see cref="RecordNotOwnedException"/> を送出し、本人の一覧は変えません。削除した記録は直近の一件として保持し、以前の一件は置き換えます。</remarks>
    /// <exception cref="RecordNotOwnedException">記録が本人の一覧にありません。</exception>
    public void DeleteRecord(TimeRecord record)
    {
        records.RemoveAt(IndexOfOwnRecord(record));
        LastDeletedRecord = record;
    }

    /// <summary>直近に削除した本人の作業記録を、削除前の識別子・時刻・所属を保って本人の一覧に戻します。</summary>
    /// <param name="record">元に戻す、直近に削除した本人の作業記録。値をそのまま一覧に加えます。</param>
    /// <remarks>指定された記録が直近に削除した一件でない場合は <see cref="RecordNotRestorableException"/> を送出します。同じプロジェクトの記録と時間が重なる場合は <see cref="RecordOverlapException"/> を送出します。終了していない記録は以後も続くものとして扱い、一方の終了と他方の開始が同じ時刻なら重なりとみなしません。プロジェクト未指定の記録は、重なりを理由に拒否しません。拒否した場合は本人の一覧と直近の削除記録を変えません。元に戻した記録は直近の一件から外れるため、もう一度戻すことはできません。</remarks>
    /// <exception cref="RecordNotRestorableException">記録が直近に削除した一件ではありません。</exception>
    /// <exception cref="RecordOverlapException">同じプロジェクトの記録と時間が重なる場合。</exception>
    public void RestoreRecord(TimeRecord record)
    {
        if (record != LastDeletedRecord)
            throw new RecordNotRestorableException();
        if (record.Project is not null && records.Any(
            other => other.Project == record.Project && record.OverlapsInTime(other)))
            throw new RecordOverlapException();

        records.Add(record);
        LastDeletedRecord = null;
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

/// <summary>同じプロジェクトの記録と時間が重なるため、削除した記録を元に戻せないことを示します。</summary>
public sealed class RecordOverlapException : Exception;
