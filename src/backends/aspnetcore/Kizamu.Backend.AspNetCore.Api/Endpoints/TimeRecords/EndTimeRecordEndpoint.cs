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
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 記録終了APIをグループへ登録します。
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
