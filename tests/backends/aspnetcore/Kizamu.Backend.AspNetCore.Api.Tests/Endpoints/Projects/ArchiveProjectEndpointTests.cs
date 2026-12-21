using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.Projects;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>アーカイブの利用者境界と、新規記録・完了記録に対する効果を API から検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class ArchiveProjectEndpointTests : ProjectEndpointTestBase
{
    /// <summary>本人が登録済みで、記録中の作業がないプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");

    /// <summary>本人の開発プロジェクトを保存した独立のテストホストを用意します。</summary>
    /// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
    /// <param name="signingKey">認証付き要求の署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
    public ArchiveProjectEndpointTests(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey)
        : base(factory, signingKey) =>
        Arrange保存済みのプロジェクト(既定の利用者, 開発);

    /// <summary>本人が指定したプロジェクトのアーカイブを受け付けることを確かめます。</summary>
    /// <returns>アーカイブの応答を確認するまでのタスク。</returns>
    [Fact]
    public async Task 本人が指定したプロジェクトのアーカイブを受け付けます()
    {
        using var client = ConfiguredFactory.CreateClient(new() { AllowAutoRedirect = false });
        using var response = await アーカイブを要求する(開発, 認証情報を用意する(), client);

        ((int)response.StatusCode).Should().BeInRange(200, 299);
    }

    /// <summary>アーカイブの成功後、同じプロジェクトを新しい記録の所属先にできないことを確かめます。</summary>
    /// <returns>開始要求への応答と本人の記録一覧を確認するまでのタスク。</returns>
    [Fact(Skip = "06-HTTP-05 アーカイブ後の開始制限は未実装です。アーカイブ済みのプロジェクトへの開始を拒否するRedで解除します。")]
    public async Task アーカイブしたプロジェクトへの開始要求にはHTTPConflictを返し記録を作成せず本人の記録一覧JSONは空のままです()
    {
        await 本人がアーカイブする();

        using var response = await 本人が記録の開始を要求する(開発);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var 一覧 = await HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する());
        一覧.StatusCode.Should().Be(HttpStatusCode.OK);
        (await 一覧.Content.ReadFromJsonAsync<JsonArray>(CancellationToken)).Should().BeEmpty();
    }

    /// <summary>アーカイブ後の一覧で、以前の完了記録の識別子、時刻と所属を確認します。</summary>
    /// <returns>アーカイブ後の作業記録一覧を確認するまでのタスク。</returns>
    [Fact(Skip = "06-HTTP-07 アーカイブAPIは未実装です。過去の完了記録と所属を維持するRedで解除します。")]
    public async Task プロジェクトをアーカイブしても一覧JSONに以前の完了記録と所属が残ります()
    {
        var 完了記録 = Arrange完了記録(開発);

        await 本人がアーカイブする();

        using var response = await HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する());
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var records = await response.Content.ReadFromJsonAsync<JsonObject[]>(CancellationToken);
        records.Should().NotBeNull();
        var record = records.Should().ContainSingle().Which;
        (record["id"]?.GetValue<Guid>()).Should().Be(完了記録.Id);
        (record["startedAt"]?.GetValue<DateTimeOffset>()).Should().Be(完了記録.StartedAt);
        (record["endedAt"]?.GetValue<DateTimeOffset>()).Should().Be(完了記録.EndedAt);
        (record["projectId"]?.GetValue<string>()).Should().Be(開発.Id);
    }

    /// <summary>アーカイブしていない本人の別のプロジェクトには記録を開始できることを確認します。</summary>
    /// <returns>開始応答のステータスと所属先を確認するまでのタスク。</returns>
    [Fact]
    public async Task アーカイブ後も別のプロジェクトへの開始要求にはHTTPCreatedを返し応答JSONの所属は指定したプロジェクトです()
    {
        var 調査 = new Project("調査", "research");
        Arrange保存済みのプロジェクト(既定の利用者, 調査);
        Arrangeアーカイブ済みのプロジェクト(開発);

        using var response = await 本人が記録の開始を要求する(調査);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        (json?["projectId"]?.GetValue<string>()).Should().Be(調査.Id);
    }

    /// <summary>過去の完了記録がある場合にも、本人のアーカイブ後は同じ所属先に記録を開始できません。</summary>
    /// <returns>アーカイブの成功と開始要求への応答を確認するまでのタスク。</returns>
    [Fact(Skip = "06-アーカイブ-15 アーカイブ後の開始制限は未実装です。完了記録がある場合の開始拒否を確認するRedで解除します。")]
    public async Task 完了記録のあるプロジェクトを本人がアーカイブすると同じプロジェクトへの開始要求にはHTTPConflictを返します()
    {
        Arrange完了記録(開発);
        await 本人がアーカイブする();

        using var response = await 本人が記録の開始を要求する(開発);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    /// <summary>他の利用者のアーカイブを拒否した直後に本人が同じプロジェクトで記録を開始できることを確かめます。</summary>
    /// <returns>両利用者の応答を確認するまでのタスク。</returns>
    [Fact(Skip = "06-HTTP-21 アーカイブAPIは未実装です。本人以外のアーカイブ要求を拒否するRedで解除します。")]
    public async Task 他の利用者のアーカイブ要求にはHTTPNotFoundを返し本人の記録開始は成功し応答JSONの所属は同じプロジェクトです()
    {
        var 調査 = new Project("調査", "research");
        Arrange保存済みのプロジェクト(既定の利用者, 調査);

        using var 他の利用者の応答 = await アーカイブを要求する(開発, 認証情報を用意する("another-user"));

        他の利用者の応答.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var 開始応答 = await 本人が記録の開始を要求する(開発);
        開始応答.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await 開始応答.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        (json?["projectId"]?.GetValue<string>()).Should().Be(開発.Id);

        using var 本人の応答 = await アーカイブを要求する(調査, 認証情報を用意する());
        ((int)本人の応答.StatusCode).Should().BeInRange(200, 299);
    }

    /// <summary>未認証のアーカイブを拒否した直後に本人が同じプロジェクトで記録を開始できることを確かめます。</summary>
    /// <returns>アーカイブの応答を確認するまでのタスク。</returns>
    [Fact(Skip = "06-認証-03 アーカイブAPIは未実装です。未認証のアーカイブを拒否するRedで解除します。")]
    public async Task 認証情報なしのアーカイブ要求にはHTTPUnauthorizedを返し本人の記録開始は成功し応答JSONの所属は同じプロジェクトです()
    {
        using var response = await アーカイブを要求する(開発, authorization: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var 開始応答 = await 本人が記録の開始を要求する(開発);
        開始応答.StatusCode.Should().Be(HttpStatusCode.Created);
        var json = await 開始応答.Content.ReadFromJsonAsync<JsonObject>(CancellationToken);
        (json?["projectId"]?.GetValue<string>()).Should().Be(開発.Id);
    }

    /// <summary>本人の保存先にある指定のプロジェクトをアーカイブ済みに置き換えます。</summary>
    /// <param name="project">本人の保存先に登録済みのプロジェクト。</param>
    void Arrangeアーカイブ済みのプロジェクト(Project project)
    {
        var projects = ConfiguredFactory.Services.GetRequiredService<IUserProjectRepositoryProvider>().For(new(既定の利用者));
        projects.Replace(project.Archive());
    }

    /// <summary>本人の作業記録に、指定のプロジェクトで完了した一件を保存します。</summary>
    /// <param name="project">記録時点の所属先。</param>
    /// <returns>アーカイブ後の一覧と照合する完了記録。</returns>
    TimeRecord Arrange完了記録(Project project)
    {
        var 開始時刻 = new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
        var 記録 = new TimeRecord(Guid.NewGuid(), 開始時刻, 開始時刻.AddHours(1), project);
        記録の保存先.Add(記録);
        return 記録;
    }

    /// <summary>アーカイブ前の完了記録を用意する本人の保存先です。</summary>
    ITimeRecordRepository 記録の保存先 =>
        ConfiguredFactory.Services.GetRequiredService<IUserTimeRecordRepositoryProvider>().For(new(既定の利用者));

    /// <summary>本人の資格情報で指定のプロジェクトに新しい記録を開始します。</summary>
    /// <param name="project">開始要求に含める記録の所属先。</param>
    /// <returns>呼び出し側で破棄する開始応答を返すタスク。</returns>
    Task<HttpResponseMessage> 本人が記録の開始を要求する(Project project) =>
        HTTP要求を送る(
            HttpMethod.Post, "/api/time-records/start", 認証情報を用意する(), 同一オリジン,
            JsonContent.Create(new { projectId = project.Id }));

    /// <summary>指定したプロジェクトのアーカイブを要求します。</summary>
    /// <param name="project">アーカイブ先の識別子を持つ登録済みプロジェクト。</param>
    /// <param name="authorization">要求者の認証情報。null のときは認証情報を付けません。</param>
    /// <param name="client">要求に使うクライアント。省略時は既定のクライアントを使います。</param>
    /// <returns>呼び出し側で破棄するアーカイブの応答を返すタスク。</returns>
    Task<HttpResponseMessage> アーカイブを要求する(
        Project project, AuthenticationHeaderValue? authorization, HttpClient? client = null) =>
        HTTP要求を送る(HttpMethod.Post, $"/api/projects/{project.Id}/archive", authorization, 同一オリジン, client: client);

    /// <summary>本人のアーカイブ要求の成功を確かめてから後続の操作に進みます。</summary>
    /// <returns>アーカイブの成功を確認するまでのタスク。</returns>
    async Task 本人がアーカイブする()
    {
        using var response = await アーカイブを要求する(開発, 認証情報を用意する());
        ((int)response.StatusCode).Should().BeInRange(200, 299);
    }
}
