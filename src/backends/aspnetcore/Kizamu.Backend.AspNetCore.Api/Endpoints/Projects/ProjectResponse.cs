namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>プロジェクトの登録結果と一覧の各要素に共通する応答本文です。</summary>
/// <param name="Id">保存先で割り当てられた識別子。識別子のないデータでは null。</param>
/// <param name="Name">登録済みのプロジェクト名。</param>
sealed record ProjectResponse(string? Id, string Name);
