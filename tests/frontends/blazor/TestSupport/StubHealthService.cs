using Kizamu.Frontend.Blazor.Presentation.Health;

namespace Kizamu.Frontend.Blazor.TestSupport;

/// <summary>接続状態のテストで、指定した応答を通信なしに返します。</summary>
public sealed class StubHealthService : IHealthService
{
    /// <summary>正常性確認で返す応答です。既定では正常を返します。</summary>
    public Task<bool> Response { get; set; } = Task.FromResult(true);

    /// <summary>設定された正常性確認の応答を返します。</summary>
    public Task<bool> CheckHealthAsync() => Response;
}
