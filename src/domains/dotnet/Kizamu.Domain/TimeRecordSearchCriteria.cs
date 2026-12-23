namespace Kizamu.Domain;

/// <summary>作業記録を期間とプロジェクトで探すための条件を表します。指定していない項目では絞り込みません。</summary>
/// <remarks>条件を加える操作は、指定済みのほかの条件を引き継いだ新しい検索条件を返し、元の検索条件は変えません。非 <see langword="null"/> のプロジェクトを指定すると識別子が同じ記録だけに一致し、所属のない記録には一致しません。<see langword="null"/> を指定すると、所属のない記録だけに一致し、プロジェクトに属する記録には一致しません。</remarks>
public sealed class TimeRecordSearchCriteria
{
    /// <summary>期間の始まりを取得します。指定していない場合は <see langword="null"/> です。</summary>
    DateTimeOffset? PeriodStart { get; init; }

    /// <summary>期間の終わりを取得します。指定していない場合は <see langword="null"/> です。</summary>
    DateTimeOffset? PeriodEnd { get; init; }

    /// <summary>所属の条件として指定されたプロジェクトを取得します。所属の条件を指定していない場合と、<see langword="null"/> を指定した場合は <see langword="null"/> です。所属の条件を指定したかどうかは <see cref="HasProjectCondition"/> で判定します。</summary>
    Project? Project { get; init; }

    /// <summary>所属の条件を指定したかどうかを取得します。<see langword="null"/> を指定した場合も <see langword="true"/> です。</summary>
    bool HasProjectCondition { get; init; }

    /// <summary>条件を何も指定していない検索条件を作ります。</summary>
    public TimeRecordSearchCriteria()
    {
    }

    /// <summary>指定済みの条件をすべて写した検索条件を作ります。条件を加える操作は、作成時に変える項目だけを上書きします。</summary>
    /// <param name="source">条件の写し元。変更しません。</param>
    TimeRecordSearchCriteria(TimeRecordSearchCriteria source)
    {
        PeriodStart = source.PeriodStart;
        PeriodEnd = source.PeriodEnd;
        Project = source.Project;
        HasProjectCondition = source.HasProjectCondition;
    }

    /// <summary>指定した時刻以降に開始した記録だけに絞る条件を加えます。</summary>
    /// <param name="instant">期間の始まり。ちょうどこの時刻に開始した記録を含みます。</param>
    /// <returns>この条件を加えた新しい検索条件。</returns>
    public TimeRecordSearchCriteria StartedFrom(DateTimeOffset instant) => new(this) { PeriodStart = instant };

    /// <summary>指定した時刻より前に開始した記録だけに絞る条件を加えます。</summary>
    /// <param name="instant">期間の終わり。ちょうどこの時刻に開始した記録は含みません。</param>
    /// <returns>この条件を加えた新しい検索条件。</returns>
    public TimeRecordSearchCriteria StartedBefore(DateTimeOffset instant) => new(this) { PeriodEnd = instant };

    /// <summary>指定した所属の記録だけに絞る条件を加えます。</summary>
    /// <param name="project">記録の所属先。識別子で照合します。<see langword="null"/> は所属のない記録だけに一致する条件を表します。</param>
    /// <returns>この条件を加えた新しい検索条件。</returns>
    public TimeRecordSearchCriteria BelongingTo(Project? project) => new(this) { Project = project, HasProjectCondition = true };

    /// <summary>記録が指定済みの条件をすべて満たすかどうかを調べます。</summary>
    /// <param name="record">条件と照合する作業記録。</param>
    /// <returns>すべての条件を満たす場合に <see langword="true"/>。</returns>
    public bool Matches(TimeRecord record) =>
        (PeriodStart is null || record.StartedAt >= PeriodStart)
        && (PeriodEnd is null || record.StartedAt < PeriodEnd)
        && (!HasProjectCondition
            || (Project is null
                ? record.Project is null
                : record.Project is not null && record.Project.Id == Project.Id));
}
