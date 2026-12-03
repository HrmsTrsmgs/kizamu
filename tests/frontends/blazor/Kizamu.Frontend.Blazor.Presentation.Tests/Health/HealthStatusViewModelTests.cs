using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.Health;

/// <summary>接続確認の応答待ち・完了・例外のそれぞれで画面に提供する状態を検証します。</summary>
public sealed class HealthStatusViewModelTests
{
    /// <summary>サーバーの接続確認が終わると接続状態に正常か失敗かが反映されます。</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task サーバーの接続確認が終わると接続状態に正常か失敗かが反映されます(bool 正常)
    {
        var tested = ArrangeViewModel(Task.FromResult(正常));

        await tested.CheckHealthAsync();

        tested.IsHealthy.Should().Be(正常);
    }

    /// <summary>サーバー接続を初めて確認すると応答が届くまで接続状態は未確定です。</summary>
    [Fact]
    public async Task サーバー接続を初めて確認すると応答が届くまで接続状態は未確定です()
    {
        var (tested, 応答) = ArrangeForサーバー接続を初めて確認すると応答が届くまで接続状態は未確定です();

        var 確認 = tested.CheckHealthAsync();

        tested.IsHealthy.Should().BeNull();
        応答.SetResult(true);
        await 確認;
    }

    /// <summary>接続先が未完了の応答を返し、テストからその応答を完了できる状態を用意します。</summary>
    static (HealthStatusViewModel ViewModel, TaskCompletionSource<bool> Response)
        ArrangeForサーバー接続を初めて確認すると応答が届くまで接続状態は未確定です()
    {
        var response = new TaskCompletionSource<bool>();
        return (ArrangeViewModel(response.Task), response);
    }

    /// <summary>サーバーの接続確認で例外が発生すると接続状態は失敗になります。</summary>
    [Fact]
    public async Task サーバーの接続確認で例外が発生すると接続状態は失敗になります()
    {
        var tested = ArrangeViewModel(Task.FromException<bool>(new InvalidOperationException()));

        await tested.CheckHealthAsync();

        tested.IsHealthy.Should().BeFalse();
    }

    /// <summary>指定した成功・失敗・保留の応答を返す接続先で画面状態を初期化します。</summary>
    static HealthStatusViewModel ArrangeViewModel(Task<bool> response) =>
        new(HealthGatewayMocks.CreateWithResponse(response));
}
