using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Frontend.Blazor.Client.Tests.Health;

public sealed class HealthStatusViewTests : IDisposable
{
    readonly BunitContext context = new();

    [Fact]
    public async Task 初回の接続確認の応答を受けて確認中から正常に表示を切り替えます()
    {
        var 応答 = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Services.AddSingleton(new HealthStatusViewModel(HealthGatewayMocks.CreateWithResponse(応答.Task)));

        var tested = context.Render<HealthStatusView>();

        tested.Find("p[aria-live='polite']").TextContent.Should().Be("サーバー接続: 確認中");
        応答.SetResult(true);
        await tested.WaitForAssertionAsync(
            () => tested.Find("p[aria-live='polite']").TextContent.Should().Be("サーバー接続: 正常"));
    }

    [Fact]
    public void 接続の確認結果が失敗なら通知欄に失敗と表示します()
    {
        context.Services.AddSingleton(new HealthStatusViewModel(HealthGatewayMocks.CreateWithResponse(Task.FromResult(false))));

        var tested = context.Render<HealthStatusView>();

        tested.Find("p[aria-live='polite']").TextContent.Should().Be("サーバー接続: 失敗");
    }

    public void Dispose() => context.Dispose();
}
