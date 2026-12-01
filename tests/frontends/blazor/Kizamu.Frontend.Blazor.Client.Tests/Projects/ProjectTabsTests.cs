using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Projects;
using Microsoft.AspNetCore.Components.Web;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

public sealed class ProjectTabsTests : IDisposable
{
    readonly BunitContext context = new();
    readonly Project 先のプロジェクトA = new("プロジェクトA");
    readonly Project 後のプロジェクトA = new("プロジェクトA");
    readonly List<Project?> 通知されたプロジェクト = [];
    readonly IRenderedComponent<ProjectTabs> tested;
    int 追加の通知回数;

    public ProjectTabsTests() =>
        tested =
            context.Render<ProjectTabs>(
                parameters => parameters
                    .Add(it => it.Projects, [先のプロジェクトA, new("プロジェクトB"), 後のプロジェクトA])
                    .Add(it => it.SelectedProject, 後のプロジェクトA)
                    .Add(it => it.OnAddProject, () => 追加の通知回数++)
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

    /// <summary>同名のプロジェクトがある場合も、選択中のタブだけがTabキーで移動できる順序に入ることを確認します。</summary>
    [Fact]
    public void 選択中のプロジェクトタブだけがTabキーで移動できる順序に入ります()
    {
        var タブのTab順 =
            from tab in tested.FindAll("[role=tab]")
            select tab.GetAttribute("tabindex");

        タブのTab順.Should().Equal("-1", "-1", "-1", "0");
    }

    [Fact]
    public void 同名のプロジェクトタブのうち先に登録された方を押すとそのプロジェクトを通知します()
    {
        tested.FindAll("[role=tab]").First(it => it.TextContent == "プロジェクトA").Click();

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(先のプロジェクトA);
    }

    /// <summary>未指定タブから右矢印キーで次のプロジェクトを選択し、フォーカスも移します。</summary>
    [Fact]
    public async Task 未指定タブで右矢印キーを押すと次のプロジェクトを選択してフォーカスを移します()
    {
        var 次のタブ = tested.FindAll("[role=tab]").First(it => it.TextContent == "プロジェクトA");

        await tested.FindAll("[role=tab]").Single(it => it.TextContent == "未指定")
            .KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(先のプロジェクトA);
        context.JSInterop.VerifyFocusAsyncInvoke().Arguments[0]
            .ShouldBeElementReferenceTo(次のタブ);
    }

    /// <summary>登録済みのプロジェクトタブから右矢印キーで隣のプロジェクトを選択し、フォーカスも移します。</summary>
    [Fact]
    public async Task 登録済みのプロジェクトタブで右矢印キーを押すと次のタブにフォーカスを移して選択します()
    {
        var 次のタブ = tested.FindAll("[role=tab]").Last(it => it.TextContent == "プロジェクトA");

        await tested.FindAll("[role=tab]").Single(it => it.TextContent == "プロジェクトB")
            .KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(後のプロジェクトA);
        context.JSInterop.VerifyFocusAsyncInvoke().Arguments[0]
            .ShouldBeElementReferenceTo(次のタブ);
    }

    /// <summary>末尾のプロジェクトタブから右矢印キーで先頭の未指定タブを選択し、フォーカスも移します。</summary>
    [Fact]
    public async Task 末尾のプロジェクトタブで右矢印キーを押すと先頭の未指定タブにフォーカスを移して選択します()
    {
        var 未指定タブ = tested.FindAll("[role=tab]").Single(it => it.TextContent == "未指定");

        await tested.FindAll("[role=tab]").Last(it => it.TextContent == "プロジェクトA")
            .KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeNull();
        context.JSInterop.VerifyFocusAsyncInvoke().Arguments[0]
            .ShouldBeElementReferenceTo(未指定タブ);
    }

    /// <summary>プロジェクトBのタブから左矢印キーで直前のプロジェクトを選択し、フォーカスも移します。</summary>
    [Fact]
    public async Task プロジェクトBのタブで左矢印キーを押すと直前のタブにフォーカスを移して選択します()
    {
        var 前のタブ = tested.FindAll("[role=tab]").First(it => it.TextContent == "プロジェクトA");
        await tested.FindAll("[role=tab]").Single(it => it.TextContent == "プロジェクトB")
            .KeyDownAsync(new KeyboardEventArgs { Key = "ArrowLeft" });

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(先のプロジェクトA);
        context.JSInterop.VerifyFocusAsyncInvoke().Arguments[0]
            .ShouldBeElementReferenceTo(前のタブ);
    }

    /// <summary>先頭の未指定タブから左矢印キーで末尾のプロジェクトを選択し、フォーカスも移します。</summary>
    [Fact]
    public async Task 先頭の未指定タブで左矢印キーを押すと末尾のタブにフォーカスを移して選択します()
    {
        var 末尾のタブ = tested.FindAll("[role=tab]").Last(it => it.TextContent == "プロジェクトA");

        await tested.FindAll("[role=tab]").Single(it => it.TextContent == "未指定")
            .KeyDownAsync(new KeyboardEventArgs { Key = "ArrowLeft" });

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(後のプロジェクトA);
        context.JSInterop.VerifyFocusAsyncInvoke().Arguments[0]
            .ShouldBeElementReferenceTo(末尾のタブ);
    }

    /// <summary>下矢印キーでは、タブの選択もフォーカスも移しません。</summary>
    [Fact]
    public async Task プロジェクトタブで下矢印キーを押しても選択を通知せずフォーカスを移しません()
    {
        await tested.FindAll("[role=tab]").Single(it => it.TextContent == "プロジェクトB")
            .KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });

        通知されたプロジェクト.Should().BeEmpty();
        context.JSInterop.VerifyNotInvoke("Blazor._internal.domWrapper.focus");
    }

    [Fact]
    public void 未指定タブを押すと選択なしを通知します()
    {
        tested.FindAll("[role=tab]").Single(it => it.TextContent == "未指定").Click();

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeNull();
    }

    [Fact]
    public void 追加ボタンを押すと追加の操作を親へ通知します()
    {
        tested.FindAll("button").Single(it => it.TextContent == "追加").Click();

        追加の通知回数.Should().Be(1);
    }

    public void Dispose() => context.Dispose();
}
