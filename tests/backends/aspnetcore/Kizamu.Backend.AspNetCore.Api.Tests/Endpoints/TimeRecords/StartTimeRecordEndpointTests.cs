using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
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

    /// <summary>二つのプロジェクトの記録を開始し、終了後の一覧でそれぞれの所属と終了状態を確認します。</summary>
    /// <returns>開始、終了、一覧取得と検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-接続-01 プロジェクト別の同時記録は未検証です。ASP.NET Coreで開始から片方の終了後の一覧までを確認するときに解除します。")]
    public async Task 二つのプロジェクトで開始し一方を終了すると一覧では所属を保ったまま他方だけが記録中です()
    {
        var 開発ID = Arrange登録済みのプロジェクト();
        var 調査ID = Arrange登録済みのプロジェクト(name: "調査");

        var 開発の記録ID = await 記録を開始する(開発ID);
        var 調査の記録ID = await 記録を開始する(調査ID);
        await 記録を終了する(調査の記録ID, 遅い時刻);

        (await 記録一覧を取得する()).Should().BeEquivalentTo<一覧の記録>(
            [new(開発の記録ID, 開発ID, null), new(調査の記録ID, 調査ID, 遅い時刻)]);
    }

    /// <summary>未指定のまま二件を開始し、指定した記録だけに終了時刻が付くことを一覧で確認します。</summary>
    /// <returns>開始、終了、一覧取得と検証が完了するまでのタスク。</returns>
    [Fact(Skip = "07-接続-09 未指定の同時記録は未検証です。ASP.NET Coreで記録IDを指定した終了と一覧を確認するときに解除します。")]
    public async Task プロジェクト未指定で二件を開始すると指定した記録だけを終了でき他方は一覧で記録中のままです()
    {
        var 先の記録ID = await 記録を開始する();
        var 後の記録ID = await 記録を開始する();

        await 記録を終了する(先の記録ID, 遅い時刻);

        (await 記録一覧を取得する()).Should().BeEquivalentTo<一覧の記録>(
            [new(先の記録ID, null, 遅い時刻), new(後の記録ID, null, null)]);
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

    /// <summary>本人として開始APIを呼び、終了や一覧との照合に使う識別子を取得します。</summary>
    /// <param name="projectId">記録の所属先。省略時は未指定で開始します。</param>
    /// <returns>開始応答から読み取った記録IDを返すタスク。</returns>
    async Task<Guid> 記録を開始する(string? projectId = null)
    {
        using var response =
            projectId is null
                ? await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start")
                : await プロジェクトを指定した開始要求を送る(projectId);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var record = await response.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        record.Should().NotBeNull();
        return record.Id;
    }

    /// <summary>本人の記録を指定の時刻に終了します。</summary>
    /// <param name="recordId">終了要求に使う記録の識別子。</param>
    /// <param name="endedAt">終了要求時にサーバーが参照する時刻。</param>
    /// <returns>終了APIの成功応答を確認するまでのタスク。</returns>
    async Task 記録を終了する(Guid recordId, DateTimeOffset endedAt)
    {
        TimeProvider.SetUtcNow(endedAt);
        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{recordId}/end");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>本人の記録一覧をAPIから取得します。</summary>
    /// <returns>各記録の識別子と所属、終了状態を返すタスク。</returns>
    async Task<一覧の記録[]> 記録一覧を取得する()
    {
        using var response = await 認証済みの一覧要求を送る();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var records = await response.Content.ReadFromJsonAsync<一覧の記録[]>(CancellationToken);
        records.Should().NotBeNull();
        return records;
    }

    /// <summary>開始した記録ごとの所属と終了状態を一覧JSONから読み取ります。</summary>
    /// <param name="Id">開始時に発行された記録ID。</param>
    /// <param name="ProjectId">所属先。未指定なら省略またはnullです。</param>
    /// <param name="EndedAt">一覧に必須の終了時刻。記録中ならnullです。</param>
    sealed record 一覧の記録(
        Guid Id,
        string? ProjectId,
        [property: JsonRequired] DateTimeOffset? EndedAt);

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

    /// <summary>指定した利用者の保存先にプロジェクトを登録します。</summary>
    /// <param name="user">プロジェクトを登録する利用者識別子。省略時は既定の利用者。</param>
    /// <param name="name">登録する名前。省略時は通常のプロジェクト名。</param>
    /// <returns>登録操作によって発行されたプロジェクト識別子。</returns>
    string Arrange登録済みのプロジェクト(string user = 既定の利用者, string name = 通常のプロジェクト名) =>
        ConfiguredFactory.Services.GetRequiredService<ProjectOperationsFactory>()
            .For(new(user)).Register(name).Id;
}
