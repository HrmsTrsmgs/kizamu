using Kizamu.Api.Contracts;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Health;

/// <summary>
/// ホストの起動を HTTP 経由で確認するための経路を定義します。
/// </summary>
static class HealthEndpoint
{
    /// <summary>起動確認の経路をアプリケーション直下に追加するための拡張です。</summary>
    /// <param name="self">稼働確認APIを追加するWebアプリケーション。</param>
    extension(WebApplication self)
    {
        /// <summary>
        /// GET /api/health に HTTP 200 と状態値 ok の JSON を返すハンドラーを登録します。
        /// </summary>
        internal void MapHealthEndpoint()
        {
            self.MapGet("/api/health", () => Results.Ok(new HealthResponse { Status = "ok" }));
        }
    }
}
