using System.Collections.Immutable;
using System.Net.Http.Json;
using System.Text.Json;
using Kizamu.Api.Contracts;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.Authentication;
using Kizamu.Frontend.Blazor.Presentation.Projects;

namespace Kizamu.Frontend.Blazor.Infrastructure.Projects;

/// <summary>プロジェクトのHTTP APIを呼び出します。HttpClientの所有権は呼び出し側にあります。</summary>
/// <param name="client">APIと同じオリジンを基底URIとするHTTPクライアント。</param>
/// <param name="token">APIへ送信する認証トークン。</param>
public sealed class ProjectApiClient(HttpClient client, string token) : IProjectGateway
{
    /// <summary>ログインした利用者のプロジェクト一覧を取得します。</summary>
    /// <returns>取得した順序のプロジェクト一覧。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または 401 以外の失敗ステータスが返った場合。</exception>
    /// <exception cref="System.Text.Json.JsonException">応答を一覧として読み取れない場合、または要素に必須の名前がない場合。</exception>
    public async Task<ImmutableArray<Project>> GetProjectsAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/projects");
        var response =
            await AuthenticatedJsonApiClient.SendAsync(
                client, token, request, ApiJsonContext.Default.ImmutableArrayProjectResponse);
        return [.. response.Select(ToDomain)];
    }

    /// <summary>一覧取得の通信失敗を、HTTPに依存しない画面側の失敗として通知します。</summary>
    async Task<ImmutableArray<Project>> IProjectGateway.GetProjectsAsync()
    {
        try
        {
            return await GetProjectsAsync();
        }
        catch (HttpRequestException error)
        {
            throw new ProjectListUnavailableException(error);
        }
    }

    /// <summary>指定した名前のプロジェクトを登録します。</summary>
    /// <param name="name">プロジェクトの名前。</param>
    /// <returns>サーバーが登録したプロジェクト。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または 401 以外の失敗ステータスが返った場合。</exception>
    /// <exception cref="System.Text.Json.JsonException">登録応答を読み取れない場合、または必須の名前がない場合。</exception>
    public async Task<Project> RegisterProjectAsync(string name)
    {
        using var request =
            new HttpRequestMessage(HttpMethod.Post, "api/projects")
            {
                Content = JsonContent.Create(new ProjectRegistrationRequest { Name = name }, ApiJsonContext.Default.ProjectRegistrationRequest)
            };
        var response =
            await AuthenticatedJsonApiClient.SendAsync(
                client, token, request, ApiJsonContext.Default.ProjectResponse);
        return ToDomain(response);
    }

    /// <summary>登録・一覧の応答で返された名前と識別子から画面用のプロジェクトを復元します。</summary>
    /// <exception cref="JsonException">応答中のプロジェクトがnullの場合。</exception>
    static Project ToDomain(ProjectResponse? response)
    {
        if (response is null)
            throw new JsonException("プロジェクトの一覧にnullが含まれています。");

        return response.Id is { } id
            ? new(response.Name, id)
            : new(response.Name);
    }
}
