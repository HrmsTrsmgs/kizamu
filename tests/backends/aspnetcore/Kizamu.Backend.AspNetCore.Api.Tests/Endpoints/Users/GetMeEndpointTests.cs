using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Users;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>認証済み利用者が本人情報を取得したときに、本人のプロジェクトが返ることを検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class GetMeEndpointTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : AuthenticatedEndpointTestBase(factory, signingKey)
{
    /// <summary>本人情報取得の JSON 応答には、本人に属する全プロジェクトの識別子と名前が含まれることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクトを登録した利用者が本人情報を要求すると本人の全プロジェクトだけが識別子と名前を含むJSONのprojects配列で返ります()
    {
        Arrange保存済みのプロジェクト("first-user", new Project("開発", "first-project"), new Project("確認", "second-project"));
        Arrange保存済みのプロジェクト("second-user", new Project("調査", "third-project"));

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        var projects = json["projects"].Should().BeOfType<JsonArray>().Which;
        projects.Select(it => (it?["id"]?.GetValue<string>(), it?["name"]?.GetValue<string>())).Should().BeEquivalentTo(
            new[] { ("first-project", "開発"), ("second-project", "確認") });
    }

    /// <summary>別の利用者のプロジェクトが保存済みでも、本人にプロジェクトがなければ空配列を含む成功応答になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task プロジェクトを登録していない利用者が本人情報を要求するとHTTPOKとprojectsが空配列のJSONが返ります()
    {
        Arrange保存済みのプロジェクト("second-user", new Project("調査", "third-project"));

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する("first-user"), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        json["projects"].Should().BeOfType<JsonArray>().Which.Should().BeEmpty();
    }

    /// <summary>本人情報取得の JSON 応答のルートには、本人の識別子を含めずプロジェクト一覧だけを返すことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済み利用者が本人情報を要求するとJSONのルートには本人識別子を含めずprojectsだけが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する(), 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        json.Select(it => it.Key).Should().Equal("projects");
    }

    /// <summary>認証済みで Sec-Fetch-Site が cross-site の本人情報要求に HTTP 403 が返ることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済みでもSecFetchSiteがcrossSiteの本人情報要求にはHTTPForbiddenが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する(), "cross-site");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>認証済みで Sec-Fetch-Site が same-site の本人情報要求に HTTP 403 が返ることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済みでもSecFetchSiteがsameSiteの本人情報要求にはHTTPForbiddenが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する(), "same-site");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>認証済みで Sec-Fetch-Site が none の本人情報要求に HTTP 403 が返ることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済みでもSecFetchSiteがnoneの本人情報要求にはHTTPForbiddenが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する(), "none");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>認証済みで Sec-Fetch-Site が unknown の本人情報要求に HTTP 403 が返ることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済みでもSecFetchSiteがunknownの本人情報要求にはHTTPForbiddenが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する(), "unknown");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>認証済みで Sec-Fetch-Site を欠く本人情報要求に HTTP 403 が返ることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 認証済みでもSecFetchSiteを欠く本人情報要求にはHTTPForbiddenが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する(), null);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>認証済みでも同一オリジンを示さない要求が拒否されることを確かめます。</summary>
    /// <param name="origin">Sec-Fetch-Site の値。null は省略を表します。</param>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Theory(Skip = "07-本人取得-13 要求元の検証は未実装です。ASP.NET Coreで同一オリジンを示さない要求を確認するときに解除します。")]
    [MemberData(nameof(同一オリジンを示さないヘッダー値))]
    public async Task 認証済みでも同一オリジンを示さずに本人情報を要求するとHTTPForbiddenが返ります(string? origin)
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", 認証情報を用意する(), origin);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>認証と要求元の両条件を満たさない場合、要求元の拒否が優先されることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "07-本人取得-15 要求元と認証の優先順は未検証です。ASP.NET Coreで両条件を満たさない要求を確認するときに解除します。")]
    public async Task 認証情報と同一オリジンを欠く本人情報要求にはHTTPForbiddenが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", null);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    /// <summary>同一オリジンでも認証情報のない要求が拒否されることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "07-本人取得-17 認証失敗は未検証です。ASP.NET Coreで認証情報の欠落を確認するときに解除します。")]
    public async Task 同一オリジンでも認証情報なしで本人情報を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", null, 同一オリジン);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>同一オリジンでも無効な認証情報による要求が拒否されることを確かめます。</summary>
    /// <returns>テスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "07-本人取得-19 認証失敗は未検証です。ASP.NET Coreで無効な認証情報を確認するときに解除します。")]
    public async Task 同一オリジンでも無効な認証情報で本人情報を要求するとHTTPUnauthorizedが返ります()
    {
        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/me", new("Bearer", "invalid"), 同一オリジン);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>指定した利用者に対応する保存先へプロジェクトを登録します。</summary>
    /// <param name="user">用意したプロジェクトの所有者となる利用者識別子。</param>
    /// <param name="projects">保存済みとして用意するプロジェクト。</param>
    void Arrange保存済みのプロジェクト(string user, params Project[] projects)
    {
        var repository = ConfiguredFactory.Services.GetRequiredService<IUserProjectRepositoryProvider>().For(new User(user));
        foreach (var project in projects)
            repository.Add(project);
    }
}
