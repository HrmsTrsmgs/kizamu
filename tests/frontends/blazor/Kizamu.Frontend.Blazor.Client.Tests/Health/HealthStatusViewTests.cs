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

    [Theory]
    [InlineData(true, "正常")]
    [InlineData(false, "失敗")]
    public async Task サーバー接続の表示は応答を待つ間は確認中で応答後は正常または失敗に切り替わります(bool 正常, string 表示)
    {
        var 応答 = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Services.AddSingleton(new HealthStatusViewModel(HealthGatewayMocks.CreateWithResponse(応答.Task)));

        var tested = context.Render<HealthStatusView>();

        tested.Find("p[aria-live='polite']").TextContent.Should().Be("サーバー接続: 確認中");
        応答.SetResult(正常);
        await tested.WaitForAssertionAsync(
            () => tested.Find("p[aria-live='polite']").TextContent.Should().Be($"サーバー接続: {表示}"));
    }

    public void Dispose() => context.Dispose();
}
