using System.Net.Http.Json;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Authentication;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.AspNetCore.Http.Features;

namespace Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;

/// <summary>
/// 記録開始APIのEndpointを構成します。
/// </summary>
static class StartTimeRecordEndpoint
{
    /// <summary>作業記録の経路グループに、認証した利用者の開始操作を追加します。</summary>
    /// <param name="self">作業記録の開始操作の経路を登録するグループ。</param>
    extension(RouteGroupBuilder self)
    {
        /// <summary>
        /// 認証済みの利用者がプロジェクトを指定または省略して作業記録を開始するPOST経路をグループに追加します。
        /// </summary>
        internal void MapStartTimeRecordEndpoint()
        {
            self.MapPost(
                "/start",
                (HttpRequest request, AuthenticatedTimeRecordOperationsProvider authentication) =>
                    EndpointAuthentication.WithAuthenticatedOperationsAsync(
                        request, authentication.ForTokenAsync,
                        async operations =>
                        {
                            var hasBody = request.HttpContext.Features
                                .GetRequiredFeature<IHttpRequestBodyDetectionFeature>().CanHaveBody;
                            var startRequest = hasBody
                                ? await request.ReadFromJsonAsync<StartTimeRecordRequest>(request.HttpContext.RequestAborted)
                                : null;
                            try
                            {
                                return Results.Json(
                                    StartTimeRecordResponseMapper.ToResponse(operations.Start(startRequest?.ProjectId)),
                                    statusCode: StatusCodes.Status201Created);
                            }
                            catch (ProjectNotFoundException)
                            {
                                return Results.NotFound();
                            }
                            catch (ProjectArchivedException)
                            {
                                return Results.Conflict();
                            }
                            catch (TimeRecordAlreadyRecordingException)
                            {
                                return Results.Conflict();
                            }
                        }));
        }
    }
}

/// <summary>作業記録を開始する要求を表します。</summary>
/// <param name="ProjectId">記録先のプロジェクト識別子。指定しない場合は未指定です。</param>
sealed record StartTimeRecordRequest(string? ProjectId);
