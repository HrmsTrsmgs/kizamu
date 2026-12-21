using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Projects;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

/// <summary>プロジェクト管理画面での名前変更対象の選択前後と入力欄の表示の接続を検証します。</summary>
public sealed class ProjectManagementTests : IDisposable
{
    /// <summary>各テストで独立したコンポーネントを描画する環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>名前変更ダイアログを開いた状態で、一覧の別のプロジェクトを選ぶとその現在名を入力欄に表示します。</summary>
    /// <returns>名前変更対象の選択と入力欄の表示の確認が完了するまでのタスク。</returns>
    [Fact]
    public async Task 名前変更ダイアログを開いたまま別のプロジェクトを選ぶとその現在名が入力欄に表示されます()
    {
        var tested = await Arrangeプロジェクト管理一覧();
        await tested.Find("button[aria-label='開発の名前を変更']").ClickAsync(new());
        tested.FindAll("[role=dialog]").Should().ContainSingle();

        await tested.Find("button[aria-label='調査の名前を変更']").ClickAsync(new());

        tested.Find("[role=dialog] input").GetAttribute("value").Should().Be("調査");
    }

    /// <summary>プロジェクト管理の一覧を表示していても、名前変更の対象が選択されるまでは名前変更ダイアログを表示しません。</summary>
    /// <returns>管理一覧の表示と名前変更ダイアログがないことの確認が完了するまでのタスク。</returns>
    [Fact(Skip = "06-画面-13 現在の画面テストは名前変更の対象を選んだ後の表示を確認しています。未選択時に名前変更欄が表示されない接続を独立して確認する工程で解除します。")]
    public async Task 管理一覧を開いて名前変更の対象を選ぶ前は名前変更欄が表示されません()
    {
        var tested = await Arrangeプロジェクト管理一覧();

        tested.FindAll("[role=dialog][aria-label='プロジェクトの名前を変更']").Should().BeEmpty();
    }

    /// <summary>登録済みの開発と調査の名前変更ボタンを表示したプロジェクト管理画面を用意します。</summary>
    /// <returns>プロジェクト管理の一覧を表示したコンポーネントを返すタスク。</returns>
    async Task<IRenderedComponent<ProjectManagement>> Arrangeプロジェクト管理一覧()
    {
        var viewModel =
            new ProjectTabsViewModel(
                ProjectGatewayMocks.CreateWithListResponse(
                    Task.FromResult<ImmutableArray<Project>>([new("開発", "development"), new("調査", "research")])));
        await viewModel.LoadAsync();
        var tested = context.Render<ProjectManagement>(parameters => parameters.Add(it => it.ViewModel, viewModel));
        tested.FindAll("button").Single(it => it.TextContent.Trim() == "プロジェクト管理").Click();
        tested.FindAll("section[aria-label='プロジェクト管理']").Should().ContainSingle();
        return tested;
    }

    /// <summary>テストで描画したコンポーネントと描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
