using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Projects;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

/// <summary>登録順・選択状態の表示と、押したタブに対応するプロジェクトの通知を検証します。</summary>
public sealed class ProjectTabsTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>登録順が先の同名プロジェクト。タブを押したときの通知対象と照合します。</summary>
    readonly Project 先のプロジェクトA = new("プロジェクトA");
    /// <summary>登録順が後の同名プロジェクト。初期選択に使ってタブの取り違えを検出します。</summary>
    readonly Project 後のプロジェクトA = new("プロジェクトA");
    /// <summary>タブ選択で親へ渡ったプロジェクトを保持します。未指定タブの通知はnullです。</summary>
    readonly List<Project?> 通知されたプロジェクト = [];
    /// <summary>同名のプロジェクトを別々のタブとして操作できることを確認する描画結果です。</summary>
    readonly IRenderedComponent<ProjectTabs> tested;
    /// <summary>追加ボタンの一度のクリックで親への通知が何度呼ばれたかを数えます。</summary>
    int 追加の通知回数;

    /// <summary>先に登録した同名の項目と区別できるよう、後の項目を選択したタブを描画します。</summary>
    public ProjectTabsTests() =>
        tested =
            context.Render<ProjectTabs>(
                parameters => parameters
                    .Add(it => it.Projects, [先のプロジェクトA, new("プロジェクトB"), 後のプロジェクトA])
                    .Add(it => it.SelectedProject, 後のプロジェクトA)
                    .Add(it => it.OnAddProject, () => 追加の通知回数++)
                    .Add(it => it.OnSelectProject, 通知されたプロジェクト.Add));

    /// <summary>プロジェクトタブは未指定を先頭にして登録順に表示します。</summary>
    [Fact]
    public void プロジェクトタブは未指定を先頭にして登録順に表示します()
    {
        var タブの表示名 =
            from tab in tested.FindAll("[role=tab]")
            select tab.TextContent;

        タブの表示名.Should().Equal("未指定", "プロジェクトA", "プロジェクトB", "プロジェクトA");
    }

    /// <summary>未指定タブだけに未指定用のCSSクラスを付けます。</summary>
    [Fact]
    public void 未指定タブだけに未指定用のCSSクラスを付けます()
    {
        tested.FindAll("[role=tab].project-tab").Should().HaveCount(4);
        tested.FindAll("[role=tab].project-default").Should().ContainSingle().Which.TextContent.Should().Be("未指定");
    }

    /// <summary>同名のプロジェクトがある場合も選択中のプロジェクトのタブだけが選択表示になります。</summary>
    [Fact]
    public void 同名のプロジェクトがある場合も選択中のプロジェクトのタブだけが選択表示になります()
    {
        var 選択状態 =
            from tab in tested.FindAll("[role=tab]")
            select tab.GetAttribute("aria-selected");

        選択状態.Should().Equal("false", "false", "false", "true");
    }

    /// <summary>同名のプロジェクトタブのうち先に登録された方を押すとそのプロジェクトを通知します。</summary>
    [Fact]
    public void 同名のプロジェクトタブのうち先に登録された方を押すとそのプロジェクトを通知します()
    {
        tested.FindAll("[role=tab]").First(it => it.TextContent == "プロジェクトA").Click();

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(先のプロジェクトA);
    }

    /// <summary>未指定タブを押すと選択なしを通知します。</summary>
    [Fact]
    public void 未指定タブを押すと選択なしを通知します()
    {
        tested.FindAll("[role=tab]").Single(it => it.TextContent == "未指定").Click();

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeNull();
    }

    /// <summary>追加ボタンを押すと追加の操作を親へ通知します。</summary>
    [Fact]
    public void 追加ボタンを押すと追加の操作を親へ通知します()
    {
        tested.FindAll("button").Single(it => it.TextContent == "追加").Click();

        追加の通知回数.Should().Be(1);
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
