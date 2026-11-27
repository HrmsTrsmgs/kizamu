using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Projects;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

public sealed class ProjectTabsTests : IDisposable
{
    readonly BunitContext context = new();
    readonly Project 先のプロジェクトA = new("プロジェクトA");
    readonly Project 後のプロジェクトA = new("プロジェクトA");
    readonly List<Project?> 通知されたプロジェクト = [];
    readonly IRenderedComponent<ProjectTabs> tested;

    public ProjectTabsTests() =>
        tested =
            context.Render<ProjectTabs>(
                parameters => parameters
                    .Add(it => it.Projects, [先のプロジェクトA, new("プロジェクトB"), 後のプロジェクトA])
                    .Add(it => it.SelectedProject, 後のプロジェクトA)
                    .Add(it => it.OnAddProject, () => { })
                    .Add(it => it.OnSelectProject, 通知されたプロジェクト.Add));

    [Fact]
    public void プロジェクトタブは未指定を先頭にして登録順に表示します()
    {
        var タブの表示名 =
            from tab in tested.FindAll("[role=tab]")
            select tab.TextContent;

        タブの表示名.Should().Equal("未指定", "プロジェクトA", "プロジェクトB", "プロジェクトA");
    }

    [Fact]
    public void 未指定タブだけに未指定用のCSSクラスを付けます()
    {
        tested.FindAll("[role=tab].project-tab").Should().HaveCount(4);
        tested.FindAll("[role=tab].project-default").Should().ContainSingle().Which.TextContent.Should().Be("未指定");
    }

    [Fact]
    public void 同名のプロジェクトがある場合も選択中のプロジェクトのタブだけが選択表示になります()
    {
        var 選択状態 =
            from tab in tested.FindAll("[role=tab]")
            select tab.GetAttribute("aria-selected");

        選択状態.Should().Equal("false", "false", "false", "true");
    }

    [Fact]
    public void 同名のプロジェクトタブのうち先に登録された方を押すとそのプロジェクトを通知します()
    {
        tested.FindAll("[role=tab]").First(it => it.TextContent == "プロジェクトA").Click();

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(先のプロジェクトA);
    }

    public void Dispose() => context.Dispose();
}
