using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;
using static TimeRecordEndpointTestBase;

/// <summary>通常の保存構成で、ホストを作り直した後も本人の記録を取得できることを検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class TimeRecordPersistenceTests(
    WebApplicationFactory<Program> factory,
    AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
{
    /// <summary>最初のホストで記録を開始し、新しいホストから同じ利用者が取得した一覧に未終了の同じ記録があることを確かめます。</summary>
    [Trait("Category", "Integration")]
    [Fact]
    public async Task 記録を開始した後にアプリを作り直しても未終了の記録を取得できます()
    {
        using var ファイル = new TemporarySqliteDatabaseFile();
        using var ホスト設定 = ArrangeFor記録を開始した後にアプリを作り直しても未終了の記録を取得できます(ファイル);
        TimeRecordResponse? startedRecord;
        using (var host = new RecordApiHost(ホスト設定, signingKey))
        {
            using var startResponse = await host.StartAsync();
            startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
            startedRecord = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
            startedRecord.Should().NotBeNull();
            startedRecord.Id.Should().NotBe(Guid.Empty);
            startedRecord.EndedAt.Should().BeNull();
        }

        using var restartedHost = new RecordApiHost(ホスト設定, signingKey);
        using var listResponse = await restartedHost.GetRecordsAsync();
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var records = await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken);
        records.Should().Equal(startedRecord);
    }

    /// <summary>再起動前後のホストに同じSQLiteファイルを指定します。</summary>
    WebApplicationFactory<Program> ArrangeFor記録を開始した後にアプリを作り直しても未終了の記録を取得できます(
        TemporarySqliteDatabaseFile file) =>
        factory.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Kizamu", file.ConnectionString));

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
