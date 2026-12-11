using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Projects;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Microsoft.AspNetCore.Components.Web;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

/// <summary>登録順・選択状態の表示と、押したタブに対応するプロジェクトの通知を検証します。</summary>
public sealed class ProjectTabsTests : IAsyncLifetime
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
    IRenderedComponent<ProjectTabs> tested = null!;
    /// <summary>追加ボタンの一度のクリックで親への通知が何度呼ばれたかを数えます。</summary>
    int 追加の通知回数;

    /// <summary>同名のプロジェクトを含むタブを、後のプロジェクトAが選択された状態で表示します。</summary>
    /// <returns>同名の二つのうち後のタブが選択され、操作の通知を検証できる画面が用意された時点で完了する非同期処理。</returns>
    public async ValueTask InitializeAsync()
    {
        var gateway = new Mock<IProjectGateway>();
        gateway.Setup(it => it.GetProjectsAsync()).ReturnsAsync([先のプロジェクトA, new("プロジェクトB"), 後のプロジェクトA]);
        var viewModel = new ProjectTabsViewModel(gateway.Object);
        await viewModel.LoadAsync();
        viewModel.SelectProject(後のプロジェクトA);
        tested =
            context.Render<ProjectTabs>(
                parameters => parameters
                    .Add(it => it.ViewModel, viewModel)
                    .Add(it => it.PanelId, "test-panel")
                    .Add(it => it.OnAddProject, () => 追加の通知回数++)
                    .Add(it => it.OnSelectProject, 通知されたプロジェクト.Add));
    }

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

    /// <summary>同名のプロジェクトがある場合も、選択中のタブだけがTabキーで移動できる順序に入ることを確認します。</summary>
    [Fact]
    public void 選択中のプロジェクトタブだけがTabキーで移動できる順序に入ります()
    {
        var タブのTab順 =
            from tab in tested.FindAll("[role=tab]")
            select tab.GetAttribute("tabindex");

        タブのTab順.Should().Equal("-1", "-1", "-1", "0");
    }

    /// <summary>同名のプロジェクトタブのうち先に登録された方を押すとそのプロジェクトを通知します。</summary>
    [Fact]
    public void 同名のプロジェクトタブのうち先に登録された方を押すとそのプロジェクトを通知します()
    {
        tested.FindAll("[role=tab]").First(it => it.TextContent == "プロジェクトA").Click();

        通知されたプロジェクト.Should().ContainSingle().Which.Should().BeSameAs(先のプロジェクトA);
    }

    /// <summary>末尾のプロジェクトタブから右矢印キーで未指定タブを選択し、フォーカスも移します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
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

    /// <summary>下矢印キーでは、タブの選択もフォーカスも移しません。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクトタブで下矢印キーを押しても選択を通知せずフォーカスを移しません()
    {
        await tested.FindAll("[role=tab]").Single(it => it.TextContent == "プロジェクトB")
            .KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });

        通知されたプロジェクト.Should().BeEmpty();
        context.JSInterop.VerifyNotInvoke("Blazor._internal.domWrapper.focus");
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
    /// <returns>描画環境を解放したことを表す完了済みの ValueTask。</returns>
    public ValueTask DisposeAsync()
    {
        context.Dispose();
        return ValueTask.CompletedTask;
    }
}
