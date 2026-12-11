using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 記録終了APIのEndpointを構成します。
/// </summary>
static class EndTimeRecordEndpoint
{
    /// <summary>作業記録の経路グループに、識別子を指定する終了操作を追加します。</summary>
    /// <param name="self">作業記録の終了操作の経路を登録するグループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 認証済みの利用者が識別子を指定して作業記録を終了するPOST経路をグループに追加します。
        /// </summary>
        internal void MapEndTimeRecordEndpoint()
        {
            self.MapPost(
                "/{id:guid}/end",
                (Guid id, HttpRequest request, AuthenticatedTimeRecordOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        request, authentication.ForTokenAsync,
                        operations => EndRecord(operations, id)));
        }
    }

    /// <summary>終了した記録を返します。利用者の保存先に対象がなければ 404、終了済みなら 409 に変換します。</summary>
    /// <param name="operations">認証済み利用者の作業記録を操作するサービス。</param>
    /// <param name="id">終了する作業記録の識別子。</param>
    /// <returns>終了結果を含むHTTP 200、対象がない場合の404、または終了済みの場合の409。</returns>
    static IResult EndRecord(TimeRecordOperations operations, Guid id)
    {
        try
        {
            return Results.Ok(TimeRecordResponseMapper.ToResponse(operations.End(id)));
        }
        catch (TimeRecordNotFoundException)
        {
            return Results.NotFound();
        }
        catch (TimeRecordAlreadyEndedException)
        {
            return Results.Conflict();
        }
    }
}
