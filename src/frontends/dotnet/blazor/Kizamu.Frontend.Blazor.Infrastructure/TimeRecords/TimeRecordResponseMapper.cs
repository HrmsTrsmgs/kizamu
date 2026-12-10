using Kizamu.Api.Contracts;
using Kizamu.Domain;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;

/// <summary>HTTP応答の記録を、画面が扱うDomainの記録に復元します。</summary>
[Mapper]
static partial class TimeRecordResponseMapper
{
    /// <summary>サーバーで確定した識別子と時刻から記録を復元します。</summary>
    /// <param name="response">サーバーで確定した識別子と開始・終了時刻を持つHTTP応答データ。</param>
    /// <returns>応答の識別子と時刻を持つ、所属未指定のDomain記録。</returns>
    internal static partial TimeRecord ToDomain(TimeRecordResponse response);
}
