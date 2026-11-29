using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Kizamu.Frontend.Blazor.Infrastructure.Health;
using Kizamu.Frontend.Blazor.Infrastructure.Projects;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure;

/// <summary>公開時のコード縮小後もHTTP応答の読み取りに必要な型情報を保持します。</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(HealthResponse))]
[JsonSerializable(typeof(ImmutableArray<TimeRecordResponse>))]
[JsonSerializable(typeof(TimeRecordResponse))]
[JsonSerializable(typeof(ProjectResponse))]
sealed partial class ApiResponseJsonContext : JsonSerializerContext;
