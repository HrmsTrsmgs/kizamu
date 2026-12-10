using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;
using static TimeRecordEndpointTestBase;

/// <summary>通常の保存構成で、ホストを作り直した後も本人の記録を取得できることを検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class TimeRecordPersistenceTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : SqlitePersistenceTestBase(factory, signingKey)
{
    /// <summary>最初のホストで記録を開始し、新しいホストから同じ利用者が取得した一覧に未終了の同じ記録があることを確かめます。</summary>
    /// <returns>開始、ホストの作り直し、一覧の照合を終えると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact]
    public async Task 記録を開始した後にアプリを作り直しても未終了の記録を取得できます()
    {
        var startedRecord = await ArrangeFor記録を開始した後にアプリを作り直しても未終了の記録を取得できます();

        using var restartedHost = CreateHost();
        using var listResponse = await restartedHost.GetRecordsAsync();
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var records = await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken);
        records.Should().Equal(startedRecord);
    }

    /// <summary>専用のホストで本人の記録を開始し、そのホストを破棄しておきます。</summary>
    /// <returns>
    /// 開始の成功と、識別子が空でない未終了の記録であることを確認し、開始に使ったホストを破棄し終えると、開始した記録を返して完了します。
    /// </returns>
    async Task<TimeRecordResponse> ArrangeFor記録を開始した後にアプリを作り直しても未終了の記録を取得できます()
    {
        using var host = CreateHost();
        using var startResponse = await host.StartAsync();
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startedRecord = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        startedRecord.Should().NotBeNull();
        startedRecord.Id.Should().NotBe(Guid.Empty);
        startedRecord.EndedAt.Should().BeNull();
        return startedRecord;
    }

    /// <summary>このケースの保存先を使うAPIホストを新しく起動します。</summary>
    /// <returns>呼び出すたびに別のホストを返します。返したホストは呼び出し側が破棄します。</returns>
    RecordApiHost CreateHost() => new(HostConfiguration, SigningKey);

    /// <summary>共通の認証設定で独立したホストを起動し、本人の記録APIを呼び出します。</summary>
    sealed class RecordApiHost(WebApplicationFactory<Program> factory, AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
        : AuthenticatedEndpointTestBase(factory, signingKey)
    {
        /// <summary>同一オリジンから本人の作業記録を開始します。</summary>
        public Task<HttpResponseMessage> StartAsync() =>
            同一オリジンの認証済みPOST要求を送る("/api/time-records/start");

        /// <summary>本人の作業記録の一覧を要求します。</summary>
        public Task<HttpResponseMessage> GetRecordsAsync() =>
            HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する());
    }
}
