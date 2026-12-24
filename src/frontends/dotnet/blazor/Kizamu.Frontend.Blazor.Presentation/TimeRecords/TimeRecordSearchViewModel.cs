using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録の検索欄で選んでいる期間とプロジェクトを管理し、条件に合う記録を取り出します。</summary>
/// <remarks>生成した直後は絞り込みません。現在は日付の保持を除く操作が未実装例外を送出します。</remarks>
public sealed class TimeRecordSearchViewModel
{
    /// <summary>検索する期間の最初の日を取得または設定します。日本時間の日付として扱い、<see langword="null"/> は始まりを限定しません。</summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>検索する期間の最後の日を取得または設定します。日本時間の日付として扱い、この日を期間に含みます。<see langword="null"/> は終わりを限定しません。</summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>指定した所属の記録だけを検索の対象にします。</summary>
    /// <param name="project">検索するプロジェクト。<see langword="null"/> は所属のない記録を表します。</param>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public void SelectProject(Project? project) => throw new NotImplementedException();

    /// <summary>プロジェクトによる絞り込みをやめ、すべての所属の記録を検索の対象にします。</summary>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public void SelectAllProjects() => throw new NotImplementedException();

    /// <summary>選んでいる条件をすべて満たす記録を取り出します。</summary>
    /// <param name="records">検索の対象となる作業記録の一覧。</param>
    /// <returns>契約上は、条件を満たす記録を元の順序で並べた一覧。</returns>
    /// <exception cref="NotImplementedException">現在は未実装のため、常に送出します。</exception>
    public IReadOnlyList<TimeRecord> Search(IReadOnlyList<TimeRecord> records) => throw new NotImplementedException();
}
