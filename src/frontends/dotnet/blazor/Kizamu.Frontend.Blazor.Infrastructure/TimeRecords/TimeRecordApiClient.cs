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
    /// <returns>サーバーから取得した順序の記録一覧。記録中と終了済みの記録を含みます。</returns>
    /// <exception cref="JsonException">成功応答が不正なJSON、記録に必須プロパティがない場合、または一覧の要素がnullの場合。</exception>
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
    /// <returns>指定したプロジェクトに所属し、サーバーが確定した識別子と開始時刻を持つ記録。</returns>
    /// <exception cref="JsonException">成功応答に必須プロパティがない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または 401 以外の失敗ステータスが返った場合。</exception>
    public async Task<TimeRecord> StartTimeRecordAsync(Project project) =>
        TimeRecordResponseMapper.ToDomain(
            await RequestJsonAsync(
                HttpMethod.Post, "api/time-records/start",
                ApiJsonContext.Default.TimeRecordResponse,
                JsonContent.Create(
                    new StartTimeRecordRequest { ProjectId = project.Id },
                    ApiJsonContext.Default.StartTimeRecordRequest)))
            .AssignProject(project);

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

    /// <summary>指定した記録の削除を要求します。成功応答を受信した時点で完了し、認証の拒否は再ログインの要求、その他の失敗ステータスはステータスコード付きの例外で伝えます。</summary>
    /// <param name="record">削除する作業記録。</param>
    /// <returns>サーバーが成功応答を返した時点で完了するタスク。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    public Task DeleteTimeRecordAsync(TimeRecord record) =>
        SendRequestAsync(HttpMethod.Delete, $"api/time-records/{record.Id}");

    /// <summary>直近に削除した記録の復元を要求します。成功応答を受信した時点で完了し、認証の拒否は再ログインの要求、その他の失敗ステータスはステータスコード付きの例外で伝えます。</summary>
    /// <param name="record">元に戻す作業記録。</param>
    /// <returns>サーバーが成功応答を返した時点で完了するタスク。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    public Task RestoreTimeRecordAsync(TimeRecord record) =>
        SendRequestAsync(HttpMethod.Post, $"api/time-records/{record.Id}/restore");

    /// <summary>指定した記録APIへ現在の利用者の認証付きHTTP要求を本文なしで送り、成功応答の本文を破棄します。401は再ログインの要求、その他の失敗ステータスはHttpRequestExceptionで伝えます。要求はこの処理で破棄します。</summary>
    /// <param name="method">要求に使用するHTTPメソッド。</param>
    /// <param name="endpoint">記録APIの要求先を示す相対URI。</param>
    /// <returns>サーバーが成功応答を返した時点で完了するタスク。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    async Task SendRequestAsync(HttpMethod method, string endpoint)
    {
        using var request = new HttpRequestMessage(method, endpoint);
        await AuthenticatedJsonApiClient.SendAsync(client, token, request);
    }

    /// <summary>指定した記録APIへ現在の利用者の認証付きHTTP要求を指定があれば本文を付けて送り、成功時はJSON応答を指定の型で返します。要求と本文はこの処理で破棄します。</summary>
    /// <typeparam name="T">記録APIの成功応答を読み取る型。</typeparam>
    /// <param name="method">要求に使用するHTTPメソッド。</param>
    /// <param name="endpoint">記録APIの要求先を示す相対URI。</param>
    /// <param name="jsonTypeInfo">成功応答のデシリアライズに使用する型情報。</param>
    /// <param name="content">要求に付ける本文。省略時は本文なし。</param>
    /// <returns>指定の型に復元したJSON応答。</returns>
    /// <exception cref="JsonException">成功応答のJSONが不正、またはnullの場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    async Task<T> RequestJsonAsync<T>(
        HttpMethod method, string endpoint, JsonTypeInfo<T> jsonTypeInfo, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, endpoint) { Content = content };
        return await AuthenticatedJsonApiClient.SendAsync(client, token, request, jsonTypeInfo);
    }
}
