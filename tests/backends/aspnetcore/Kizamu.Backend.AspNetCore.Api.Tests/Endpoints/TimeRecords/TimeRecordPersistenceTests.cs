using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>再起動をまたいで本人の記録が残るという、通常構成での永続化の目標を示す統合テストです。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class TimeRecordPersistenceTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>最初のホストで記録を開始し、新しいホストから同じ利用者が取得した一覧に未終了の同じ記録があることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Trait("Category", "Integration")]
    [Fact(Skip = "永続化を通常構成へ接続し、テストごとに保存領域を隔離・破棄できるようになったら解除する")]
    public async Task 記録を開始した後にアプリを作り直しても未終了の記録を取得できます()
    {
        using var startResponse = await 同一オリジンの認証済みPOST要求を送る("/api/time-records/start");
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startedRecord = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        startedRecord.Should().NotBeNull();
        startedRecord.Id.Should().NotBe(Guid.Empty);
        startedRecord.EndedAt.Should().BeNull();

        Client.Dispose();
        await ConfiguredFactory.DisposeAsync();

        await using var restartedRoot = new WebApplicationFactory<Program>();
        await using var restartedFactory = CreateConfiguredFactory(restartedRoot);
        using var restartedClient = restartedFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/time-records");
        request.Headers.Authorization = 認証情報を用意する();
        using var listResponse = await restartedClient.SendAsync(request, CancellationToken);
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var records = await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken);
        records.Should().Equal(startedRecord);
    }
}
