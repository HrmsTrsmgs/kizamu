using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Health;

public sealed class HealthStatusViewModelTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task サーバーの接続確認が終わると接続状態に正常か失敗かが反映されます(bool 正常)
    {
        var tested = 接続確認の応答を設定したViewModelを作る(Task.FromResult(正常));

        await tested.CheckHealthAsync();

        tested.IsHealthy.Should().Be(正常);
    }

    [Fact]
    public async Task サーバー接続を初めて確認すると応答が届くまで接続状態は未確定です()
    {
        var 応答 = new TaskCompletionSource<bool>();
        var tested = 接続確認の応答を設定したViewModelを作る(応答.Task);

        var 確認 = tested.CheckHealthAsync();

        tested.IsHealthy.Should().BeNull();
        応答.SetResult(true);
        await 確認;
    }

    [Fact]
    public async Task サーバーの接続確認で例外が発生すると接続状態は失敗になります()
    {
        var tested = 接続確認の応答を設定したViewModelを作る(Task.FromException<bool>(new InvalidOperationException()));

        await tested.CheckHealthAsync();

        tested.IsHealthy.Should().BeFalse();
    }

    static HealthStatusViewModel 接続確認の応答を設定したViewModelを作る(Task<bool> response) =>
        new(HealthGatewayMocks.CreateWithResponse(response));
}
