using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>検索欄の選択肢と、日付・プロジェクトの入力が一覧に渡す検索結果へ反映されることを検証します。</summary>
public sealed class TimeRecordSearchViewTests : IDisposable
{
    /// <summary>選択肢に表示し、検索で選ぶプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>開発の次に表示する別のプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");
    /// <summary>日本時間の8月1日に開始した、開発に属する記録です。</summary>
    readonly TimeRecord 一日の開発の記録;
    /// <summary>日本時間の8月2日に開始した、所属のない記録です。</summary>
    readonly TimeRecord 二日の未指定の記録 = TimeRecord.Start(DateTimeOffset.Parse("2026-08-02T09:00:00+09:00"));

    /// <summary>ケースごとにコンポーネントを分離する描画環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>二件の記録と二つのプロジェクトを渡して、初回アクセス時に描画した検索欄です。</summary>
    IRenderedComponent<TimeRecordSearchView> Tested => field ??=
        context.Render<TimeRecordSearchView>(
            parameters => parameters
                .Add(it => it.Records, [一日の開発の記録, 二日の未指定の記録])
                .Add(it => it.Projects, [開発, 調査]));

    /// <summary>検索欄が一覧部品に渡した検索結果を表示順で取得します。</summary>
    IReadOnlyList<TimeRecord> 検索結果 =>
        Tested.FindComponent<Stub<TimeRecordListView>>().Instance.Parameters.Get(it => it.Records);

    /// <summary>検索結果として一覧へ渡した記録を観測できる前提を用意します。</summary>
    /// <remarks>プロジェクトを持つ記録の生成と、一覧部品のスタブ登録を行います。</remarks>
    public TimeRecordSearchViewTests()
    {
        // 開発フィールドを使うため、フィールド初期化子ではなくここで生成する。
        一日の開発の記録 = TimeRecord.Start(DateTimeOffset.Parse("2026-08-01T09:00:00+09:00"), 開発);
        context.ComponentFactories.AddStub<TimeRecordListView>();
    }

    /// <summary>条件を入力する前は渡されたすべての記録を一覧へ渡します。</summary>
    [Fact]
    public void 条件を入力する前は渡されたすべての記録を一覧へ渡します()
    {
        検索結果.Should().Equal(一日の開発の記録, 二日の未指定の記録);
    }

    /// <summary>プロジェクトの選択肢にすべてと未指定と登録済みのプロジェクトを順に表示します。</summary>
    [Fact(Skip = "記録検索・Blazorの検索欄 2: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトの選択肢にすべてと未指定と登録済みのプロジェクトを順に表示します()
    {
        var 選択肢 =
            from option in Tested.FindAll("option")
            select option.TextContent;
        選択肢.Should().Equal("すべて", "未指定", "開発", "調査");
    }

    /// <summary>開始日を入力するとその日以降に開始した記録だけを一覧へ渡します。</summary>
    [Fact(Skip = "記録検索・Blazorの検索欄 3: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 開始日を入力するとその日以降に開始した記録だけを一覧へ渡します()
    {
        入力する("開始日", "2026-08-02");

        検索結果.Should().Equal(二日の未指定の記録);
    }

    /// <summary>終了日を入力するとその日までに開始した記録だけを一覧へ渡します。</summary>
    [Fact(Skip = "記録検索・Blazorの検索欄 4: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 終了日を入力するとその日までに開始した記録だけを一覧へ渡します()
    {
        入力する("終了日", "2026-08-01");

        検索結果.Should().Equal(一日の開発の記録);
    }

    /// <summary>プロジェクトを選ぶとそのプロジェクトの記録だけを一覧へ渡します。</summary>
    [Fact(Skip = "記録検索・Blazorの検索欄 5: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを選ぶとそのプロジェクトの記録だけを一覧へ渡します()
    {
        プロジェクトを選ぶ("開発");

        検索結果.Should().Equal(一日の開発の記録);
    }

    /// <summary>未指定を選ぶと所属のない記録だけを一覧へ渡します。</summary>
    [Fact(Skip = "記録検索・Blazorの検索欄 6: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 未指定を選ぶと所属のない記録だけを一覧へ渡します()
    {
        プロジェクトを選ぶ("未指定");

        検索結果.Should().Equal(二日の未指定の記録);
    }

    /// <summary>プロジェクトを選んだまま記録が増えると条件に合う記録だけを一覧に加えます。</summary>
    [Fact(Skip = "記録検索・Blazorの検索欄 7: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを選んだまま記録が増えると条件に合う記録だけを一覧に加えます()
    {
        var 三日の時刻 = DateTimeOffset.Parse("2026-08-03T09:00:00+09:00");
        var 増えた開発の記録 = TimeRecord.Start(三日の時刻, 開発);
        var 増えた調査の記録 = TimeRecord.Start(三日の時刻, 調査);
        プロジェクトを選ぶ("開発");

        Tested.Render(parameters => parameters.Add(
            it => it.Records, [一日の開発の記録, 二日の未指定の記録, 増えた開発の記録, 増えた調査の記録]));

        検索結果.Should().Equal(一日の開発の記録, 増えた開発の記録);
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定したラベルの入力欄の値を変更します。</summary>
    /// <param name="label">入力欄に付いているラベルの文字列。</param>
    /// <param name="value">入力欄へ設定する値。</param>
    void 入力する(string label, string value)
    {
        var inputId = Tested.FindAll("label").Single(it => it.TextContent.Trim() == label).GetAttribute("for");
        Tested.Find($"#{inputId}").Change(value);
    }

    /// <summary>選択肢の表示名を指定して、検索するプロジェクトを選びます。</summary>
    /// <param name="name">選択肢に表示されている名前。</param>
    void プロジェクトを選ぶ(string name) =>
        入力する(
            "プロジェクト",
            Tested.FindAll("option").Single(it => it.TextContent == name).GetAttribute("value") ?? name);
}
