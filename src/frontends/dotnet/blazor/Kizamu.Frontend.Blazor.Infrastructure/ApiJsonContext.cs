using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Kizamu.Api.Contracts;

namespace Kizamu.Frontend.Blazor.Infrastructure;

/// <summary>公開時のコード縮小後もHTTP JSONの生成と読み取りに必要な型情報を保持します。</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(HealthResponse))]
[JsonSerializable(typeof(ImmutableArray<TimeRecordListResponse>))]
[JsonSerializable(typeof(TimeRecordResponse))]
[JsonSerializable(typeof(StartTimeRecordRequest))]
[JsonSerializable(typeof(ProjectRegistrationRequest))]
[JsonSerializable(typeof(ProjectResponse))]
[JsonSerializable(typeof(MeResponse))]
sealed partial class ApiJsonContext : JsonSerializerContext;

/// <summary>本人情報の応答から所属プロジェクトを取得します。</summary>
sealed class MeResponse
{
    /// <summary>本人に所属するプロジェクトを応答順に保持します。</summary>
    public required ImmutableArray<ProjectResponse> Projects { get; init; }
}
