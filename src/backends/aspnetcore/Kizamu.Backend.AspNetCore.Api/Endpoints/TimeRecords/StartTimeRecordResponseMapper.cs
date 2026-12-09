using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>記録開始操作の結果からHTTP応答を組み立てます。</summary>
[Mapper]
static partial class StartTimeRecordResponseMapper
{
    /// <summary>開始時刻とプロジェクト識別子を含む応答へ変換します。</summary>
    [MapValue(nameof(StartTimeRecordResponse.EndedAt), null)]
    internal static partial StartTimeRecordResponse ToResponse(StartTimeRecordResult result);
}
