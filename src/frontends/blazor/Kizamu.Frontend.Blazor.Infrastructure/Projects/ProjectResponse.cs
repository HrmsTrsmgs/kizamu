using System.Text.Json.Serialization;

namespace Kizamu.Frontend.Blazor.Infrastructure.Projects;

/// <summary>HTTP APIで交換するプロジェクトです。</summary>
/// <param name="Name">プロジェクトの名前。</param>
public readonly record struct ProjectResponse([property: JsonRequired] string Name);
