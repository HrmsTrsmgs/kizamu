using System.Collections.Immutable;
using System.Net.Http.Json;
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
    public async Task<ImmutableArray<Project>> GetProjectsAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/projects");
        var response = await AuthenticatedJsonApiClient.SendAsync(
            client, token, request, ApiJsonContext.Default.ImmutableArrayProjectResponse);
        return [.. response.Select(ToDomain)];
    }

    /// <summary>指定した名前のプロジェクトを登録します。</summary>
    /// <param name="name">プロジェクトの名前。</param>
    /// <returns>サーバーが登録したプロジェクト。</returns>
    public async Task<Project> RegisterProjectAsync(string name)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/projects")
        {
            Content = JsonContent.Create(new ProjectRegistrationRequest(name), ApiJsonContext.Default.ProjectRegistrationRequest)
        };
        var response = await AuthenticatedJsonApiClient.SendAsync(
            client, token, request, ApiJsonContext.Default.ProjectResponse);
        return ToDomain(response);
    }

    static Project ToDomain(ProjectResponse response) => new(response.Name, response.Id);
}
