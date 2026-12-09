using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>記録開始操作の結果からHTTP応答を組み立てます。</summary>
[Mapper]
static partial class StartTimeRecordResponseMapper
{
    /// <summary>開始結果を、終了時刻がnullで所属識別子を含むHTTP応答へ変換します。</summary>
    /// <param name="result">記録開始操作が確定した識別子、開始時刻、所属識別子。</param>
    /// <returns>終了時刻がnullの記録開始応答。</returns>
    [MapValue(nameof(StartTimeRecordResponse.EndedAt), null)]
    internal static partial StartTimeRecordResponse ToResponse(StartTimeRecordResult result);
}
