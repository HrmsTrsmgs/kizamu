namespace Kizamu.Domain;

/// <summary>作業記録を期間とプロジェクトで探すための条件を表します。指定していない項目では絞り込みません。</summary>
/// <remarks>条件を加える操作は新しい検索条件を返します。現在は各操作が未実装例外を送出します。</remarks>
public sealed class TimeRecordSearchCriteria
{
    /// <summary>指定した時刻以降に開始した記録だけに絞る条件を加えます。</summary>
    /// <param name="instant">期間の始まり。ちょうどこの時刻に開始した記録を含みます。</param>
    /// <returns>契約上は、この条件を加えた新しい検索条件。</returns>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public TimeRecordSearchCriteria StartedFrom(DateTimeOffset instant) => throw new NotImplementedException();

    /// <summary>指定した時刻より前に開始した記録だけに絞る条件を加えます。</summary>
    /// <param name="instant">期間の終わり。ちょうどこの時刻に開始した記録は含みません。</param>
    /// <returns>契約上は、この条件を加えた新しい検索条件。</returns>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public TimeRecordSearchCriteria StartedBefore(DateTimeOffset instant) => throw new NotImplementedException();

    /// <summary>指定した所属の記録だけに絞る条件を加えます。</summary>
    /// <param name="project">記録の所属先。識別子で照合します。<see langword="null"/> は所属のない記録を表します。</param>
    /// <returns>契約上は、この条件を加えた新しい検索条件。</returns>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public TimeRecordSearchCriteria BelongingTo(Project? project) => throw new NotImplementedException();

    /// <summary>記録が指定済みの条件をすべて満たすかどうかを調べます。</summary>
    /// <param name="record">条件と照合する作業記録。</param>
    /// <returns>契約上は、すべての条件を満たす場合に <see langword="true"/>。</returns>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public bool Matches(TimeRecord record) => throw new NotImplementedException();
}
