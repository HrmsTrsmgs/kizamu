namespace Kizamu.Frontend.Blazor.Presentation.Health;

/// <summary>サーバー接続の確認結果を保持します。</summary>
/// <param name="service">サーバーの接続を確認するサービス。</param>
public sealed class HealthStatusViewModel(IHealthGateway service)
{
    /// <summary>初回の応答を待つ間はnull、確認後は直近の成否を返します。</summary>
    public bool? IsHealthy { get; private set; }

    /// <summary>接続を確認し、応答が得られなかった場合も失敗として扱います。</summary>
    /// <returns>接続確認の結果が <see cref="IsHealthy"/> に反映された時点で完了するタスク。</returns>
    public async Task CheckHealthAsync()
    {
        try
        {
            IsHealthy = await service.CheckHealthAsync();
        }
        catch
        {
            IsHealthy = false;
        }
    }
}
