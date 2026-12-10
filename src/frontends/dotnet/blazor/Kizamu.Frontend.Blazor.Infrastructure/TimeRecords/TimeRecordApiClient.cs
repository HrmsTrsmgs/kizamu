using System.Collections.Immutable;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Kizamu.Api.Contracts;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.Authentication;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;

/// <summary>作業記録のHTTP APIを呼び出します。HttpClientの所有権は呼び出し側にあります。</summary>
/// <param name="client">APIと同じオリジンを基底URIとするHTTPクライアント。</param>
/// <param name="token">APIへ送信する認証トークン。</param>
public sealed class TimeRecordApiClient(HttpClient client, string token) : ITimeRecordGateway
{
    /// <summary>サーバーが保持している作業記録を取得します。</summary>
    /// <returns>記録中と終了済みの記録を含む一覧。</returns>
    /// <exception cref="JsonException">成功応答の記録に必須プロパティがない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または 401 以外の失敗ステータスが返った場合。</exception>
    public async Task<ImmutableArray<TimeRecord>> GetTimeRecordsAsync()
    {
        var responseRecords =
            await RequestJsonAsync(
                HttpMethod.Get, "api/time-records",
                ApiJsonContext.Default.ImmutableArrayTimeRecordResponse);

        return
            [.. from record in responseRecords
                select TimeRecordResponseMapper.ToDomain(
                    record ?? throw new JsonException("時間記録の一覧にnullが含まれています。"))];
    }

    /// <summary>プロジェクト未指定の記録を開始します。</summary>
    /// <returns>サーバーが確定した記録と開始時刻。</returns>
    /// <exception cref="JsonException">成功応答に必須プロパティがない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または 401 以外の失敗ステータスが返った場合。</exception>
    public async Task<TimeRecord> StartTimeRecordAsync() =>
        TimeRecordResponseMapper.ToDomain(
            await RequestJsonAsync(
                HttpMethod.Post, "api/time-records/start",
                ApiJsonContext.Default.TimeRecordResponse));

    /// <summary>指定したプロジェクトの記録を開始します。</summary>
    /// <param name="project">記録先のプロジェクト。</param>
    /// <returns>サーバーが確定した記録と開始時刻。</returns>
    /// <exception cref="JsonException">成功応答に必須プロパティがない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または 401 以外の失敗ステータスが返った場合。</exception>
    public async Task<TimeRecord> StartTimeRecordAsync(Project project)
    {
        using var request =
            new HttpRequestMessage(HttpMethod.Post, "api/time-records/start")
            {
                Content = JsonContent.Create(
                    new StartTimeRecordRequest { ProjectId = project.Id },
                    ApiJsonContext.Default.StartTimeRecordRequest)
            };
        return TimeRecordResponseMapper.ToDomain(
            await AuthenticatedJsonApiClient.SendAsync(
                client, token, request, ApiJsonContext.Default.TimeRecordResponse));
    }

    /// <summary>指定した記録を終了します。</summary>
    /// <param name="record">終了する作業記録。</param>
    /// <returns>サーバーが確定した終了時刻を含む記録。</returns>
    /// <exception cref="JsonException">成功応答に必須プロパティがない場合。</exception>
    /// <exception cref="InvalidDataException">成功応答が指定した記録と一致しないか、終了時刻を含まない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または 401 以外の失敗ステータスが返った場合。</exception>
    public async Task<TimeRecord> EndTimeRecordAsync(TimeRecord record)
    {
        var response =
            await RequestJsonAsync(
                HttpMethod.Post, $"api/time-records/{record.Id}/end",
                ApiJsonContext.Default.TimeRecordResponse);
        if (response.Id != record.Id || response.EndedAt is null)
            throw new InvalidDataException("終了応答に指定した記録の終了時刻が含まれていません。");
        return TimeRecordResponseMapper.ToDomain(response);
    }

    /// <summary>記録APIへの要求を作成・破棄し、現在の利用者の認証情報で応答を読み取ります。</summary>
    async Task<T> RequestJsonAsync<T>(HttpMethod method, string endpoint, JsonTypeInfo<T> jsonTypeInfo)
    {
        using var request = new HttpRequestMessage(method, endpoint);
        return await AuthenticatedJsonApiClient.SendAsync(client, token, request, jsonTypeInfo);
    }
}
