namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>プロジェクト一覧で利用者に提示する一件分の情報です。</summary>
/// <param name="Id">保存先で割り当てられた識別子。識別子のないデータでは null。</param>
/// <param name="Name">保存されているプロジェクト名。</param>
public sealed record GetProjectResult(string? Id, string Name);
