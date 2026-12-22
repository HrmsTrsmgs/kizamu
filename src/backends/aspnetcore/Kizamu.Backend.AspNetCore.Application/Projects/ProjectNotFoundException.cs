namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>
/// 利用者本人の保存先に指定したプロジェクトが存在しないことを示します。
/// </summary>
public sealed class ProjectNotFoundException : Exception;
