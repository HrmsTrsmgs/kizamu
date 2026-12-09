using Kizamu.Api.Contracts;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>記録操作の結果からHTTP応答を組み立てます。</summary>
[Mapper]
static partial class TimeRecordResponseMapper
{
    /// <summary>保存済みの記録を一覧の一要素に変換します。記録中の終了時刻と未指定のプロジェクトIDはnullです。</summary>
    /// <param name="result">一覧取得結果に含まれる作業記録一件の情報。</param>
    /// <returns>識別子、時刻、所属識別子を含む一覧の応答データ。</returns>
    internal static partial TimeRecordListResponse ToListResponse(GetTimeRecordResult result);

    /// <summary>終了した記録を、確定した終了時刻を含む応答へ変換します。</summary>
    /// <param name="result">記録終了操作が確定した識別子、開始時刻、終了時刻。</param>
    /// <returns>終了した作業記録のHTTP応答データ。</returns>
    internal static partial TimeRecordResponse ToResponse(EndTimeRecordResult result);
}
