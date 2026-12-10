using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Api.Contracts;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>SQLiteを指定したホストを作り直した後の、本人と別の利用者のプロジェクト一覧を検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class ProjectPersistenceTests : IDisposable
{
    /// <summary>テストケースごとの保存先です。ホストを作り直しても内容を保ち、ケースの終了時に削除します。</summary>
    readonly TemporarySqliteDatabaseFile database = new();

    /// <summary>保存先を指定したホスト構成です。ケース内で起動する各ホストの元になり、ケースの終了時に破棄します。</summary>
    readonly WebApplicationFactory<Program> hostConfiguration;

    /// <summary>各ホストへの要求を認証する、テストクラス間で共有の署名鍵です。</summary>
    readonly AuthenticatedEndpointTestBase.SigningKeyFixture signingKey;

    /// <summary>テストケースごとの保存先と、それを指定したホスト構成を用意します。</summary>
    /// <param name="factory">保存先の指定を加える元のホスト構成です。</param>
    /// <param name="signingKey">認証済みの要求に使う署名鍵です。</param>
    public ProjectPersistenceTests(
        WebApplicationFactory<Program> factory,
        AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    {
        hostConfiguration =
            factory.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Kizamu", database.ConnectionString));
        this.signingKey = signingKey;
    }

    /// <summary>このケースのホスト構成を破棄してから、保存先を削除します。</summary>
    public void Dispose()
    {
        hostConfiguration.Dispose();
        database.Dispose();
    }

    /// <summary>最初のホストで登録したプロジェクトを、作り直したホストで同じ利用者の一覧から照合します。</summary>
    /// <returns>登録、ホストの作り直し、一覧の照合を終えると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact]
    public async Task プロジェクトを登録した後にアプリを作り直しても本人の一覧から取得できます()
    {
        const string projectName = "開発";
        var registered = await Arrange本人のプロジェクトを登録する(projectName);

        using var restartedHost = CreateHost();
        using var response = await restartedHost.GetProjectsAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var projects = await response.Content.ReadFromJsonAsync<ProjectResponse[]>(CancellationToken);
        var listed = projects.Should().ContainSingle().Which;
        listed.Id.Should().Be(registered.Id);
        listed.Name.Should().Be(projectName);
    }

    /// <summary>本人がプロジェクトを登録した後のホストの作り直しで、別の利用者の一覧が空のままであることを照合します。</summary>
    /// <returns>登録、ホストの作り直し、別の利用者の一覧の照合を終えると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact(Skip = "永続化 5: SQLiteの利用者の分離を確かめる追加例の登録で、今回は有効にするテストを選ばないため。永続化 2の変更をコミットした後に解除します。")]
    public async Task プロジェクトを登録した後にアプリを作り直しても別の利用者の一覧には本人のプロジェクトが含まれません()
    {
        await Arrange本人のプロジェクトを登録する("開発");

        using var restartedHost = CreateHost();
        using var response = await restartedHost.GetProjectsAsync("second-user");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ProjectResponse[]>(CancellationToken)).Should().BeEmpty();
    }

    /// <summary>このケースの保存先を使うAPIホストを新しく起動します。</summary>
    /// <returns>呼び出すたびに別のホストを返します。返したホストは呼び出し側が破棄します。</returns>
    ProjectApiHost CreateHost() => new(hostConfiguration, signingKey);

    /// <summary>専用のホストで本人のプロジェクトを登録し、そのホストを破棄しておきます。</summary>
    /// <param name="name">登録するプロジェクトの名前です。</param>
    /// <returns>
    /// 登録の成功と識別子が空でないことを確認し、登録に使ったホストを破棄し終えると、登録結果を返して完了します。
    /// </returns>
    async Task<ProjectResponse> Arrange本人のプロジェクトを登録する(string name)
    {
        using var host = CreateHost();
        using var registration = await host.RegisterAsync(name);
        registration.StatusCode.Should().Be(HttpStatusCode.Created);
        var registered = await registration.Content.ReadFromJsonAsync<ProjectResponse>(CancellationToken);
        registered.Should().NotBeNull();
        registered.Id.Should().NotBeNullOrWhiteSpace();
        return registered;
    }

    /// <summary>本人として登録し、本人または指定した利用者として一覧を取得する独立したAPIホストです。</summary>
    /// <param name="factory">保存先を指定したホスト構成です。このホストを破棄しても、構成は破棄しません。</param>
    /// <param name="signingKey">認証済みの要求に使う署名鍵です。</param>
    sealed class ProjectApiHost(WebApplicationFactory<Program> factory, AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
        : AuthenticatedEndpointTestBase(factory, signingKey)
    {
        /// <summary>同一オリジンから指定した名前でプロジェクトを登録します。</summary>
        /// <param name="name">登録するプロジェクトの名前です。</param>
        /// <returns>登録の応答を受け取ると完了します。応答は呼び出し側が破棄します。</returns>
        public Task<HttpResponseMessage> RegisterAsync(string name) =>
            HTTP要求を送る(
                HttpMethod.Post, "/api/projects", 認証情報を用意する(), 同一オリジン,
                JsonContent.Create(new ProjectRegistrationRequest { Name = name }));

        /// <summary>認証済みの利用者のプロジェクト一覧を要求します。</summary>
        /// <param name="user">一覧を要求する利用者の識別子です。省略すると本人として要求します。</param>
        /// <returns>一覧の応答を受け取ると完了します。応答は呼び出し側が破棄します。</returns>
        public Task<HttpResponseMessage> GetProjectsAsync(string user = 既定の利用者) =>
            HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する(user), 同一オリジン);
    }
}
