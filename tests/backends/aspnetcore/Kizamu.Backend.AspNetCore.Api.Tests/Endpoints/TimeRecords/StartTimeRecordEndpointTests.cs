using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>記録開始の HTTP 応答と、認証・要求元により開始を拒否したときの保存状態を検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class StartTimeRecordEndpointTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>登録する通常のプロジェクトの名前です。</summary>
    const string 通常のプロジェクト名 = "開発";

    /// <summary>認証情報のない開始要求が 401 になり、記録が追加されないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 未認証の利用者が記録の開始を要求するとHTTPUnauthorizedが返り認証済み利用者の保存先は空のままです()
    {
        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", authorization: null, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        保存先().All.Should().BeEmpty();
    }

    /// <summary>開始要求に対し、201 と新しい識別子・開始時刻・null の終了時刻を持つ JSON が返ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録を開始するとHTTPCreatedと識別子と開始時刻とendedAtがnullのJSONが返されます()
    {
        using var response = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start");

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        json.Should().NotBeNull();
        var id = json["id"];
        id.Should().NotBeNull();
        id.GetValue<Guid>().Should().NotBe(Guid.Empty);
        var startedAt = json["startedAt"];
        startedAt.Should().NotBeNull();
        startedAt.GetValue<DateTimeOffset>().Should().Be(早い時刻);
        json.Should().ContainKey("endedAt");
        json["endedAt"].Should().BeNull();
    }

    /// <summary>本人のプロジェクトを指定した記録開始の応答に、その識別子が含まれることを確認します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 本人のプロジェクトを指定して開始すると記録の所属をJSONで返します()
    {
        var projectId = Arrange登録済みのプロジェクト();

        using var response = await プロジェクトを指定した開始要求を送る(projectId);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        (json?["projectId"]?.GetValue<string>()).Should().Be(projectId);
    }

    /// <summary>進行中の記録がある本人のプロジェクトへの開始要求が 409 になることを確認します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 進行中の記録がある本人のプロジェクトを指定して開始するとHTTPConflictを返します()
    {
        var projectId = Arrange登録済みのプロジェクト();
        ArrangeFor進行中の記録がある本人のプロジェクトを指定して開始するとHTTPConflictを返します(projectId);

        using var response = await プロジェクトを指定した開始要求を送る(projectId);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    /// <summary>指定したプロジェクトに進行中の記録を用意します。</summary>
    /// <param name="projectId">開始要求の対象と同じプロジェクトを識別する ID。</param>
    void ArrangeFor進行中の記録がある本人のプロジェクトを指定して開始するとHTTPConflictを返します(string projectId) =>
        保存先().Add(TimeRecord.Start(早い時刻, new Project(通常のプロジェクト名, projectId)));

    /// <summary>他の利用者のプロジェクトを指定した記録開始が404になることを確認します。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 他の利用者のプロジェクトを指定して開始するとHTTPNotFoundを返します()
    {
        var projectId = Arrange登録済みのプロジェクト("another-user");

        using var response = await プロジェクトを指定した開始要求を送る(projectId);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>認証済みでも同一オリジンを示さない要求は 403 になり、保存先が空のままであることを確かめます。</summary>
    /// <param name="secFetchSite">送信する Sec-Fetch-Site。null はヘッダーの欠落を表します。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [MemberData(nameof(同一オリジンを示さないヘッダー値))]
    public async Task 認証済みでもSecFetchSiteが同一オリジンを示さない開始要求ではHTTPForbiddenが返り保存先は空のままです(string? secFetchSite)
    {
        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", 認証情報を用意する(), secFetchSite);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        保存先().All.Should().BeEmpty();
    }

    /// <summary>指定されたプロジェクトを記録先とする認証済みの開始要求を送ります。</summary>
    /// <param name="projectId">開始要求の JSON で指定するプロジェクト識別子。</param>
    /// <returns>HTTP 応答を返すタスク。応答の破棄は呼び出し側が行います。</returns>
    async Task<HttpResponseMessage> プロジェクトを指定した開始要求を送る(string projectId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/time-records/start")
        {
            Content = JsonContent.Create(new { projectId }),
        };
        request.Headers.Authorization = 認証情報を用意する();
        request.Headers.Add("Sec-Fetch-Site", 同一オリジン);
        return await Client.SendAsync(request, CancellationToken);
    }

    /// <summary>指定した利用者の保存先に通常のプロジェクトを登録します。</summary>
    /// <param name="user">プロジェクトを登録する利用者識別子。省略時は既定の利用者。</param>
    /// <returns>登録操作によって発行されたプロジェクト識別子。</returns>
    string Arrange登録済みのプロジェクト(string user = 既定の利用者) =>
        ConfiguredFactory.Services.GetRequiredService<ProjectOperationsFactory>()
            .For(new(user)).Register(通常のプロジェクト名).Id;
}
