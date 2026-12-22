using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録の検索欄で選んでいる期間とプロジェクトを管理し、条件に合う記録を取り出します。</summary>
/// <remarks>生成した直後は絞り込みません。現在は開始日だけを絞り込みに反映し、終了日による絞り込みは未実装です。検索欄の開閉、所属の選択操作と選んでいる所属の取得は未実装例外を送出します。</remarks>
public sealed class TimeRecordSearchViewModel
{
    /// <summary>検索欄を開いているかどうかを取得します。生成した直後は閉じています。</summary>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public bool IsOpen => throw new NotImplementedException();

    /// <summary>検索欄を開きます。</summary>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public void Open() => throw new NotImplementedException();

    /// <summary>検索欄を閉じます。</summary>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public void Close() => throw new NotImplementedException();

    /// <summary>検索する期間の最初の日を取得または設定します。日本時間の日付として扱い、<see langword="null"/> は始まりを限定しません。</summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>検索する期間の最後の日を取得または設定します。日本時間の日付として扱い、この日を期間に含みます。<see langword="null"/> は終わりを限定しません。</summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>選んでいるプロジェクトを取得します。<see cref="SelectProject"/> に渡した値を返し、所属のない記録を選んでいるときと、プロジェクトで絞り込んでいないときは <see langword="null"/> です。両者は <see cref="IsAllProjectsSelected"/> で区別します。</summary>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public Project? SelectedProject => throw new NotImplementedException();

    /// <summary>プロジェクトで絞り込まず、すべての所属の記録を検索の対象にしているかどうかを取得します。生成した直後は <see langword="true"/> で、<see cref="SelectProject"/> で選ぶと <see langword="false"/>、<see cref="SelectAllProjects"/> で <see langword="true"/> に戻ります。</summary>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public bool IsAllProjectsSelected => throw new NotImplementedException();

    /// <summary>指定した所属の記録だけを検索の対象にします。</summary>
    /// <param name="project">検索するプロジェクト。<see langword="null"/> は所属のない記録を表します。</param>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public void SelectProject(Project? project) => throw new NotImplementedException();

    /// <summary>プロジェクトによる絞り込みをやめ、すべての所属の記録を検索の対象にします。</summary>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public void SelectAllProjects() => throw new NotImplementedException();

    /// <summary>選んでいる条件をすべて満たす記録を取り出します。</summary>
    /// <param name="records">検索の対象となる作業記録の一覧。</param>
    /// <returns>契約上は、条件を満たす記録を元の順序で並べた一覧。現在は開始日だけを条件とし、開始日を選んでいれば日本時間のその日の0時以降に開始した記録を、渡された順のまま返します。</returns>
    public IReadOnlyList<TimeRecord> Search(IReadOnlyList<TimeRecord> records)
    {
        if (StartDate is not { } startDate)
        {
            return records;
        }

        var criteria = new TimeRecordSearchCriteria().StartedFrom(new DateTimeOffset(startDate, TimeOnly.MinValue, JapanTime.Offset));
        return [.. records.Where(criteria.Matches)];
    }
}
