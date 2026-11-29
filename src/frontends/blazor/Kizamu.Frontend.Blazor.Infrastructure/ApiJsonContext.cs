using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Kizamu.Frontend.Blazor.Infrastructure.Health;
using Kizamu.Frontend.Blazor.Infrastructure.Projects;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure;

/// <summary>公開時のコード縮小後もHTTP JSONの生成と読み取りに必要な型情報を保持します。</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(HealthResponse))]
[JsonSerializable(typeof(ImmutableArray<TimeRecordResponse>))]
[JsonSerializable(typeof(TimeRecordResponse))]
[JsonSerializable(typeof(ProjectRegistrationRequest))]
[JsonSerializable(typeof(ProjectResponse))]
[JsonSerializable(typeof(ImmutableArray<ProjectResponse>))]
sealed partial class ApiJsonContext : JsonSerializerContext;
