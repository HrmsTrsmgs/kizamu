namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>プロジェクトの登録が完了したときに呼び出し元へ返す情報です。</summary>
/// <param name="Name">登録したプロジェクト名。</param>
public sealed record RegisterProjectResult(string Name);
