using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>選んだ日付を日本時間の期間として扱うことと、プロジェクトの選択・解除による検索結果、検索欄の開閉、選んでいるプロジェクトの読み取りを検証します。</summary>
public sealed class TimeRecordSearchViewModelTests
{
    /// <summary>検索の期間として選ぶ日本時間の日付です。</summary>
    static readonly DateOnly 当日 = new(2026, 8, 2);

    /// <summary>当日が始まる直前に開始した記録です。</summary>
    readonly TimeRecord 前日の最後の記録 = Arrange記録("2026-08-01T23:59:59.999+09:00");
    /// <summary>日本時間の当日0時ちょうどに開始した記録です。</summary>
    readonly TimeRecord 当日の最初の記録 = Arrange記録("2026-08-02T00:00:00+09:00");
    /// <summary>当日が終わる直前に開始した記録です。</summary>
    readonly TimeRecord 当日の最後の記録 = Arrange記録("2026-08-02T23:59:59.999+09:00");
    /// <summary>日本時間の翌日0時ちょうどに開始した記録です。</summary>
    readonly TimeRecord 翌日の最初の記録 = Arrange記録("2026-08-03T00:00:00+09:00");
    /// <summary>当日の前後の境界を含む検索対象です。</summary>
    readonly IReadOnlyList<TimeRecord> 日付の異なる記録;

    /// <summary>検索で選ぶプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>開発に属する、当日に開始した記録です。</summary>
    readonly TimeRecord 開発の記録;
    /// <summary>開発とは別のプロジェクトに属する、当日に開始した記録です。</summary>
    readonly TimeRecord 調査の記録 = Arrange記録("2026-08-02T10:00:00+09:00", new Project("調査", "research"));
    /// <summary>所属のない、当日に開始した記録です。</summary>
    readonly TimeRecord 未指定の記録 = Arrange記録("2026-08-02T11:00:00+09:00");
    /// <summary>所属の異なる三件の検索対象です。</summary>
    readonly IReadOnlyList<TimeRecord> 所属の異なる記録;

    /// <summary>条件をまだ選んでいない検索欄のモデルです。</summary>
    readonly TimeRecordSearchViewModel tested = new();

    /// <summary>日付の境界と所属のそれぞれを確かめる検索対象を用意します。</summary>
    public TimeRecordSearchViewModelTests()
    {
        開発の記録 = Arrange記録("2026-08-02T09:00:00+09:00", 開発);
        日付の異なる記録 = [前日の最後の記録, 当日の最初の記録, 当日の最後の記録, 翌日の最初の記録];
        所属の異なる記録 = [開発の記録, 調査の記録, 未指定の記録];
    }

    /// <summary>条件を選ばなければすべての記録を渡された順に取得できます。</summary>
    [Fact]
    public void 条件を選ばなければすべての記録を渡された順に取得できます()
    {
        tested.Search([翌日の最初の記録, 前日の最後の記録]).Should().Equal(翌日の最初の記録, 前日の最後の記録);
    }

    /// <summary>開始日を選ぶと日本時間でその日の0時以降に開始した記録だけを取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 2: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 開始日を選ぶと日本時間でその日の0時以降に開始した記録だけを取得できます()
    {
        tested.StartDate = 当日;

        tested.Search(日付の異なる記録).Should().Equal(当日の最初の記録, 当日の最後の記録, 翌日の最初の記録);
    }

    /// <summary>終了日を選ぶと日本時間でその日のうちに開始した記録までを取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 3: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 終了日を選ぶと日本時間でその日のうちに開始した記録までを取得できます()
    {
        tested.EndDate = 当日;

        tested.Search(日付の異なる記録).Should().Equal(前日の最後の記録, 当日の最初の記録, 当日の最後の記録);
    }

    /// <summary>開始日と終了日に同じ日を選ぶとその日に開始した記録だけを取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 4: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 開始日と終了日に同じ日を選ぶとその日に開始した記録だけを取得できます()
    {
        tested.StartDate = 当日;
        tested.EndDate = 当日;

        tested.Search(日付の異なる記録).Should().Equal(当日の最初の記録, 当日の最後の記録);
    }

    /// <summary>選んだ開始日と終了日を空に戻すとすべての記録を取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 5: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 選んだ開始日と終了日を空に戻すとすべての記録を取得できます()
    {
        tested.StartDate = 当日;
        tested.EndDate = 当日;

        tested.StartDate = null;
        tested.EndDate = null;

        tested.Search(日付の異なる記録).Should().Equal(日付の異なる記録);
    }

    /// <summary>プロジェクトを選ぶとそのプロジェクトの記録だけを取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 6: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを選ぶとそのプロジェクトの記録だけを取得できます()
    {
        tested.SelectProject(開発);

        tested.Search(所属の異なる記録).Should().Equal(開発の記録);
    }

    /// <summary>未指定を選ぶと所属のない記録だけを取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 7: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 未指定を選ぶと所属のない記録だけを取得できます()
    {
        tested.SelectProject(null);

        tested.Search(所属の異なる記録).Should().Equal(未指定の記録);
    }

    /// <summary>プロジェクトを選んだ後にすべてへ戻すとすべての記録を取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 8: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを選んだ後にすべてへ戻すとすべての記録を取得できます()
    {
        tested.SelectProject(開発);

        tested.SelectAllProjects();

        tested.Search(所属の異なる記録).Should().Equal(所属の異なる記録);
    }

    /// <summary>開始日とプロジェクトを選ぶと両方の条件を満たす記録だけを取得できます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 9: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 開始日とプロジェクトを選ぶと両方の条件を満たす記録だけを取得できます()
    {
        var 前日の開発の記録 = Arrange記録("2026-08-01T09:00:00+09:00", 開発);
        tested.StartDate = 当日;
        tested.SelectProject(開発);

        tested.Search([前日の開発の記録, .. 所属の異なる記録]).Should().Equal(開発の記録);
    }

    /// <summary>生成直後は検索欄が閉じています。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 10: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 生成直後は検索欄が閉じています()
    {
        tested.IsOpen.Should().BeFalse();
    }

    /// <summary>開くと検索欄が開いた状態になります。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 11: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 開くと検索欄が開いた状態になります()
    {
        tested.Open();

        tested.IsOpen.Should().BeTrue();
    }

    /// <summary>開いた検索欄を閉じると閉じた状態になります。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 12: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 開いた検索欄を閉じると閉じた状態になります()
    {
        tested.Open();

        tested.Close();

        tested.IsOpen.Should().BeFalse();
    }

    /// <summary>生成直後はすべてのプロジェクトを選んでいます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 13: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 生成直後はすべてのプロジェクトを選んでいます()
    {
        tested.IsAllProjectsSelected.Should().BeTrue();
        tested.SelectedProject.Should().BeNull();
    }

    /// <summary>プロジェクトを選ぶとそのプロジェクトを選んでいる状態になります。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 14: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを選ぶとそのプロジェクトを選んでいる状態になります()
    {
        tested.SelectProject(開発);

        tested.SelectedProject.Should().BeSameAs(開発);
        tested.IsAllProjectsSelected.Should().BeFalse();
    }

    /// <summary>未指定を選ぶと、すべてではなく所属のない記録を選んでいる状態になります。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 15: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 未指定を選ぶとすべてではなく所属のない記録を選んでいる状態になります()
    {
        tested.SelectProject(null);

        tested.SelectedProject.Should().BeNull();
        tested.IsAllProjectsSelected.Should().BeFalse();
    }

    /// <summary>プロジェクトを選んだ後にすべてへ戻すとすべてのプロジェクトを選んでいる状態に戻ります。</summary>
    [Fact(Skip = "記録検索・Blazorの検索条件 16: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを選んだ後にすべてへ戻すとすべてのプロジェクトを選んでいる状態に戻ります()
    {
        tested.SelectProject(開発);

        tested.SelectAllProjects();

        tested.IsAllProjectsSelected.Should().BeTrue();
        tested.SelectedProject.Should().BeNull();
    }

    /// <summary>指定した時刻に開始し、30分後に終了した記録を用意します。</summary>
    /// <param name="startedAt">日本時間のオフセットを付けた開始時刻。</param>
    /// <param name="project">記録の所属先。省略時は所属なし。</param>
    /// <returns>検索の対象となる終了済みの記録。</returns>
    static TimeRecord Arrange記録(string startedAt, Project? project = null)
    {
        var instant = DateTimeOffset.Parse(startedAt);
        return new(Guid.NewGuid(), instant, instant.AddMinutes(30), project);
    }
}
