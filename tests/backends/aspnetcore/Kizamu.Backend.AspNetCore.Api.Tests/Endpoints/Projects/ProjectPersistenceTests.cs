using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Api.Contracts;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>SQLiteを指定したホストを作り直した後に、本人のプロジェクトを取得できることを検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class ProjectPersistenceTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
{
    /// <summary>最初のホストで登録したプロジェクトを、作り直したホストで同じ利用者の一覧から照合します。</summary>
    [Trait("Category", "Integration")]
    [Fact(Skip = "永続化 2: プロジェクトの保存先がメモリのため。プロジェクトのSQLite永続化に着手する際に解除します。")]
    public async Task プロジェクトを登録した後にアプリを作り直しても本人の一覧から取得できます()
    {
        using var database = new TemporarySqliteDatabaseFile();
        using var hostConfiguration =
            ArrangeForプロジェクトを登録した後にアプリを作り直しても本人の一覧から取得できます(database);
        const string projectName = "開発";
        string? projectId;
        using (var host = new ProjectApiHost(hostConfiguration, signingKey))
        {
            using var registration = await host.RegisterAsync(projectName);
            registration.StatusCode.Should().Be(HttpStatusCode.Created);
            var registered = await registration.Content.ReadFromJsonAsync<ProjectResponse>(CancellationToken);
            registered.Should().NotBeNull();
            projectId = registered.Id;
            projectId.Should().NotBeNullOrWhiteSpace();
        }

        using var restartedHost = new ProjectApiHost(hostConfiguration, signingKey);
        using var response = await restartedHost.GetProjectsAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var projects = await response.Content.ReadFromJsonAsync<ProjectResponse[]>(CancellationToken);
        var listed = projects.Should().ContainSingle().Which;
        listed.Id.Should().Be(projectId);
        listed.Name.Should().Be(projectName);
    }

    /// <summary>再起動前後のホストが同じSQLiteファイルを開くようにします。</summary>
    WebApplicationFactory<Program> ArrangeForプロジェクトを登録した後にアプリを作り直しても本人の一覧から取得できます(
        TemporarySqliteDatabaseFile file) =>
        factory.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Kizamu", file.ConnectionString));

    /// <summary>既定の利用者として登録と一覧取得を行う独立したAPIホストです。</summary>
    sealed class ProjectApiHost(WebApplicationFactory<Program> factory, AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
        : AuthenticatedEndpointTestBase(factory, signingKey)
    {
        /// <summary>同一オリジンから指定した名前でプロジェクトを登録します。</summary>
        public Task<HttpResponseMessage> RegisterAsync(string name) =>
            HTTP要求を送る(
                HttpMethod.Post, "/api/projects", 認証情報を用意する(), 同一オリジン,
                JsonContent.Create(new ProjectRegistrationRequest { Name = name }));

        /// <summary>認証済みの本人のプロジェクト一覧を要求します。</summary>
        public Task<HttpResponseMessage> GetProjectsAsync() =>
            HTTP要求を送る(HttpMethod.Get, "/api/projects", 認証情報を用意する(), 同一オリジン);
    }
}
