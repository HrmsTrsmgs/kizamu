using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>作業記録一覧の認証、利用者ごとの絞り込み、JSON に表れる保存内容を検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class GetTimeRecordsEndpointTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>一覧要求のパス末尾にスラッシュがあってもなくても、未認証なら 401 になることを確かめます。</summary>
    /// <param name="path">未認証で GET を送る一覧パス。</param>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Theory]
    [InlineData("/api/time-records")]
    [InlineData("/api/time-records/")]
    public async Task 記録一覧のURLの末尾にスラッシュがあってもなくても未認証の要求にはHTTPUnauthorizedが返ります(string path)
    {
        using var response = await Client.GetAsync(path, CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>Google クライアント ID を設定していないホストでも、認証情報のない一覧要求が 401 になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task GoogleクライアントIDが設定されていなくても未認証の記録一覧要求にはHTTPUnauthorizedが返ります()
    {
        await using var factoryWithoutClientId = ArrangeForGoogleクライアントIDが設定されていなくても未認証の記録一覧要求にはHTTPUnauthorizedが返ります();
        using var apiClient = factoryWithoutClientId.CreateClient();

        using var response = await apiClient.GetAsync("/api/time-records", CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>GoogleクライアントIDが未設定のAPIテストホストを用意します。</summary>
    /// <returns>Google クライアント ID の設定を欠くファクトリー。呼び出し側で破棄します。</returns>
    WebApplicationFactory<Program> ArrangeForGoogleクライアントIDが設定されていなくても未認証の記録一覧要求にはHTTPUnauthorizedが返ります() =>
        ConfiguredFactory.WithWebHostBuilder(
            builder => builder.ConfigureAppConfiguration(
                (_, configuration) => configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["GOOGLE_CLIENT_ID"] = null
                    })));

    /// <summary>各利用者の一覧に本人の記録だけが返り、記録中と終了済みの時刻が区別されることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録が保存済みの二人が一覧を要求すると各自の記録だけがJSON配列で返ります()
    {
        var firstRecord = Arrange保存済みの記録(遅い時刻, user: "first-user");
        var endedRecord = Arrange保存済みの記録(早い時刻, 遅い時刻, user: "first-user");
        var secondRecord = Arrange保存済みの記録(早い時刻, user: "second-user");

        using var firstResponse = await 認証済みの一覧要求を送る("first-user");
        using var secondResponse = await 認証済みの一覧要求を送る("second-user");

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await firstResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().BeEquivalentTo([
            new TimeRecordResponse(firstRecord.Id, 遅い時刻, null),
            new TimeRecordResponse(endedRecord.Id, 早い時刻, 遅い時刻)]);
        (await secondResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().Equal(
            new TimeRecordResponse(secondRecord.Id, 早い時刻, null));
    }

    /// <summary>異なるプロジェクトの記録と未指定の記録を、一覧の JSON で識別できることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 一覧のJSONから記録IDごとに所属先のプロジェクトまたは未指定を識別できます()
    {
        const string developmentProjectId = "development";
        const string researchProjectId = "research";
        var (developmentRecordId, researchRecordId, unassignedRecordId) =
            ArrangeFor一覧のJSONから記録IDごとに所属先のプロジェクトまたは未指定を識別できます(developmentProjectId, researchProjectId);

        using var response = await 認証済みの一覧要求を送る();

        var records = await response.Content.ReadFromJsonAsync<JsonObject[]>(CancellationToken);
        records.Should().NotBeNull();
        var recordProjects =
            from record in records
            select (Id: record["id"]?.GetValue<Guid>(), ProjectId: record["projectId"]?.GetValue<string>());
        recordProjects.Should().BeEquivalentTo<(Guid? Id, string? ProjectId)>(
            [(developmentRecordId, developmentProjectId),
            (researchRecordId, researchProjectId),
            (unassignedRecordId, null)]);
    }

    /// <summary>異なる二つのプロジェクトの記録と未指定の記録を、既定の利用者の保存先へ追加します。</summary>
    /// <param name="developmentProjectId">開発プロジェクトを識別する任意の ID。</param>
    /// <param name="researchProjectId">開発と区別する調査プロジェクトの ID。</param>
    /// <returns>開発所属、調査所属、未指定の順に用意した各記録の識別子。</returns>
    (Guid Development, Guid Research, Guid Unassigned) ArrangeFor一覧のJSONから記録IDごとに所属先のプロジェクトまたは未指定を識別できます(
        string developmentProjectId, string researchProjectId)
    {
        var repository = 保存先();
        var developmentRecord = new TimeRecord(Guid.NewGuid(), 早い時刻, 遅い時刻, new Project("開発", developmentProjectId));
        var researchRecord = new TimeRecord(Guid.NewGuid(), 早い時刻, 遅い時刻, new Project("調査", researchProjectId));
        repository.Add(developmentRecord);
        repository.Add(researchRecord);
        var unassignedRecord = Arrange保存済みの記録(早い時刻, 遅い時刻);
        return (developmentRecord.Id, researchRecord.Id, unassignedRecord.Id);
    }

    /// <summary>記録のない利用者にも一覧の GET が成功し、空の JSON 配列が返ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録が保存されていない利用者の一覧要求にはHTTPOKと空のJSON配列が返ります()
    {
        using var response = await 認証済みの一覧要求を送る();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().BeEmpty();
    }

    /// <summary>開始と終了を順に要求した記録が、一覧の JSON に同じ識別子と確定した終了時刻で残ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 開始と終了のAPIに送った記録が一覧APIのJSONに終了済みの記録として残ります()
    {
        using var startResponse = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start");
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startedRecord = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        startedRecord.Should().NotBeNull();

        TimeProvider.SetUtcNow(遅い時刻);
        using var endResponse = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{startedRecord.Id}/end");
        endResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var response = await 認証済みの一覧要求を送る();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken)).Should().Equal(
            new TimeRecordResponse(startedRecord.Id, startedRecord.StartedAt, 遅い時刻));
    }
}
