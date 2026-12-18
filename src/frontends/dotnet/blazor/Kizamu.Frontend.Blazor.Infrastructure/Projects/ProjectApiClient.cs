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

    /// <summary>ログインした利用者のプロジェクト一覧を取得します。通信で取得できなければ一覧取得失敗として通知します。</summary>
    /// <returns>ログインした利用者のプロジェクト一覧。取得した順序を保ちます。</returns>
    /// <exception cref="ProjectListUnavailableException">一覧取得の通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="JsonException">応答を一覧として読み取れない場合、または要素に必須の名前がない場合。</exception>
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

    /// <summary>登録済みプロジェクトの名前変更を要求します。</summary>
    /// <param name="project">名前を変更するプロジェクト。</param>
    /// <param name="name">変更後の名前。</param>
    /// <returns>名前変更要求の完了。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    /// <exception cref="HttpRequestException">通信に失敗した場合、または401以外の失敗ステータスが返った場合。</exception>
    public async Task RenameProjectAsync(Project project, string name)
    {
        using var request =
            new HttpRequestMessage(HttpMethod.Patch, $"api/projects/{project.Id}")
            {
                Content = CreateNameContent(name)
            };
        using var response = await AuthenticatedJsonApiClient.SendAsync(client, token, request);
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
                Content = CreateNameContent(name)
            };
        var response =
            await AuthenticatedJsonApiClient.SendAsync(
                client, token, request, ApiJsonContext.Default.ProjectResponse);
        return ToDomain(response);
    }

    /// <summary>登録または名前変更に使用するプロジェクト名のJSON本文を作成します。</summary>
    /// <param name="name">要求するプロジェクト名。</param>
    /// <returns>呼び出し側が所有するJSON本文。</returns>
    static JsonContent CreateNameContent(string name) =>
        JsonContent.Create(new ProjectRegistrationRequest { Name = name }, ApiJsonContext.Default.ProjectRegistrationRequest);

    /// <summary>登録・一覧の応答で返された名前と識別子から画面用のプロジェクトを復元します。</summary>
    /// <param name="response">登録または一覧取得で受信したプロジェクト情報。</param>
    /// <returns>応答の名前と識別子を持つプロジェクト。識別子がない場合は名前だけで復元します。</returns>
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
