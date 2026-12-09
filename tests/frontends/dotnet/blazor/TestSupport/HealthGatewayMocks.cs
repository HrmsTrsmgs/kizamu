using Kizamu.Frontend.Blazor.Presentation.Health;
using Moq;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>接続確認の応答を指定するためのテスト補助です。</summary>
public static class HealthGatewayMocks
{
    /// <summary>指定した応答を通信なしで返す接続確認サービスを作ります。</summary>
    /// <param name="response">接続確認で返すタスク。</param>
    /// <returns>指定されたタスクを接続確認の応答として返すテスト用サービス。</returns>
    public static IHealthGateway CreateWithResponse(Task<bool> response)
    {
        var service = new Mock<IHealthGateway>();
        service.Setup(it => it.CheckHealthAsync()).Returns(response);
        return service.Object;
    }
}
