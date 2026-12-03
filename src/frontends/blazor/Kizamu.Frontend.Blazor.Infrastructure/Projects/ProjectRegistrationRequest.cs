using System.Text.Json.Serialization;

namespace Kizamu.Frontend.Blazor.Infrastructure.Projects;

/// <summary>プロジェクト登録APIへの要求です。</summary>
/// <param name="Name">プロジェクトの名前。</param>
public readonly record struct ProjectRegistrationRequest(
    [property: JsonRequired] string Name);
