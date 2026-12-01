using System.Text.Json.Serialization;

namespace Kizamu.Frontend.Blazor.Infrastructure.Projects;

/// <summary>HTTP APIから返されるプロジェクトです。</summary>
/// <param name="Name">プロジェクトの名前。</param>
public readonly record struct ProjectResponse([property: JsonRequired] string Name);
