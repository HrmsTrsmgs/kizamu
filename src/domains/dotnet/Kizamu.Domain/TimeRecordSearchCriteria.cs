namespace Kizamu.Domain;

/// <summary>作業記録を期間とプロジェクトで探すための条件を表します。指定していない項目では絞り込みません。</summary>
/// <remarks>条件を加える操作は新しい検索条件を返します。プロジェクトを指定すると識別子が同じ記録だけに一致します。所属のない記録との照合は未対応で、プロジェクトを指定した条件で所属のない記録を照合すると例外になります。<see langword="null"/> を指定しても絞り込みません。</remarks>
public sealed class TimeRecordSearchCriteria
{
    /// <summary>期間の始まりを取得します。指定していない場合は <see langword="null"/> です。</summary>
    DateTimeOffset? PeriodStart { get; init; }

    /// <summary>期間の終わりを取得します。指定していない場合は <see langword="null"/> です。</summary>
    DateTimeOffset? PeriodEnd { get; init; }

    /// <summary>所属の条件として指定されたプロジェクトを取得します。指定していない場合は <see langword="null"/> です。</summary>
    Project? Project { get; init; }

    /// <summary>指定した時刻以降に開始した記録だけに絞る条件を加えます。</summary>
    /// <param name="instant">期間の始まり。ちょうどこの時刻に開始した記録を含みます。</param>
    /// <returns>この条件を加えた新しい検索条件。</returns>
    public TimeRecordSearchCriteria StartedFrom(DateTimeOffset instant) => new() { PeriodStart = instant };

    /// <summary>指定した時刻より前に開始した記録だけに絞る条件を加えます。</summary>
    /// <param name="instant">期間の終わり。ちょうどこの時刻に開始した記録は含みません。</param>
    /// <returns>この条件を加えた新しい検索条件。</returns>
    public TimeRecordSearchCriteria StartedBefore(DateTimeOffset instant) => new() { PeriodEnd = instant };

    /// <summary>指定した所属の記録だけに絞る条件を加えます。</summary>
    /// <param name="project">記録の所属先。識別子で照合します。<see langword="null"/> は所属のない記録を表します。</param>
    /// <returns>この条件を加えた新しい検索条件。</returns>
    public TimeRecordSearchCriteria BelongingTo(Project? project) => new() { Project = project };

    /// <summary>記録が指定済みの条件をすべて満たすかどうかを調べます。</summary>
    /// <param name="record">条件と照合する作業記録。</param>
    /// <returns>すべての条件を満たす場合に <see langword="true"/>。</returns>
    public bool Matches(TimeRecord record) =>
        (PeriodStart is null || record.StartedAt >= PeriodStart)
        && (PeriodEnd is null || record.StartedAt < PeriodEnd)
        && (Project is null || record.Project!.Id == Project.Id);
}
