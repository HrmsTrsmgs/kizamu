namespace Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

/// <summary>新しいプロジェクトを登録する POST 要求の本文です。</summary>
/// <param name="Name">利用者が指定したプロジェクト名。</param>
sealed record RegisterProjectRequest(string Name);
