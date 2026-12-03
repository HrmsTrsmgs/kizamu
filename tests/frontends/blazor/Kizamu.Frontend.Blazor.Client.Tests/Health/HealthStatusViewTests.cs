using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Frontend.Blazor.Client.Tests.Health;

/// <summary>応答待ちと接続確認の成否に応じて通知欄に表示する文言を検証します。</summary>
public sealed class HealthStatusViewTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>初回の接続確認の応答を受けて確認中から正常に表示を切り替えます。</summary>
    [Fact]
    public async Task 初回の接続確認の応答を受けて確認中から正常に表示を切り替えます()
    {
        var (tested, 応答) = ArrangeFor初回の接続確認の応答を受けて確認中から正常に表示を切り替えます();

        tested.Find("p[aria-live='polite']").TextContent.Should().Be("サーバー接続: 確認中");
        応答.SetResult(true);
        await tested.WaitForAssertionAsync(
            () => tested.Find("p[aria-live='polite']").TextContent.Should().Be("サーバー接続: 正常"));
    }

    /// <summary>初回の接続確認を応答待ちにし、後から完了させられる表示を用意します。</summary>
    (IRenderedComponent<HealthStatusView> View, TaskCompletionSource<bool> Response)
        ArrangeFor初回の接続確認の応答を受けて確認中から正常に表示を切り替えます()
    {
        var response = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        return (Arrange接続状態(response.Task), response);
    }

    /// <summary>接続の確認結果が失敗なら通知欄に失敗と表示します。</summary>
    [Fact]
    public void 接続の確認結果が失敗なら通知欄に失敗と表示します()
    {
        var tested = Arrange接続状態(Task.FromResult(false));

        tested.Find("p[aria-live='polite']").TextContent.Should().Be("サーバー接続: 失敗");
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>指定の接続確認応答を返すViewModelで接続状態を描画します。</summary>
    IRenderedComponent<HealthStatusView> Arrange接続状態(Task<bool> response)
    {
        context.Services.AddSingleton(new HealthStatusViewModel(HealthGatewayMocks.CreateWithResponse(response)));
        return context.Render<HealthStatusView>();
    }
}
