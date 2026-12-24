using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;
using static TimeRecordEndpointTestBase;

/// <summary>SQLiteを指定したホストで、作り直した後も本人の記録を取得できることを検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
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
        (await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken))
            .Should().Equal(startedRecord);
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

    /// <summary>最初のホストでプロジェクトを指定して開始した記録が、新しいホストの一覧でも同じ所属を持つことを確かめます。</summary>
    /// <returns>登録と開始、ホストの作り直し、所属の照合を終えると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact]
    public async Task プロジェクトを指定して開始した記録はアプリを作り直しても所属を保って取得できます()
    {
        var (recordId, projectId) =
            await ArrangeForプロジェクトを指定して開始した記録はアプリを作り直しても所属を保って取得できます();

        using var restartedHost = CreateHost();
        using var listResponse = await restartedHost.GetRecordsAsync();

        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken))
            .Should().BeEquivalentTo([new { Id = recordId, ProjectId = projectId }]);
    }

    /// <summary>専用のホストで本人のプロジェクト「開発」の記録を開始し、そのホストを破棄しておきます。</summary>
    /// <returns>開始の成功を確認し、使ったホストを破棄し終えると、開始した記録と所属先の識別子を返して完了します。</returns>
    async Task<(Guid RecordId, string ProjectId)> ArrangeForプロジェクトを指定して開始した記録はアプリを作り直しても所属を保って取得できます()
    {
        using var host = CreateHost();
        return await Arrange開発の進行中の記録(host);
    }

    /// <summary>最初のホストでプロジェクトを指定して開始し終了した記録が、新しいホストの一覧でも同じ所属と終了時刻を持つことを確かめます。</summary>
    /// <returns>登録と開始と終了、ホストの作り直し、所属と終了時刻の照合を終えると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact]
    public async Task プロジェクトを指定して開始し終了した記録はアプリを作り直しても所属と終了時刻を保って取得できます()
    {
        var (recordId, projectId, endedAt) =
            await ArrangeForプロジェクトを指定して開始し終了した記録はアプリを作り直しても所属と終了時刻を保って取得できます();

        using var restartedHost = CreateHost();
        using var listResponse = await restartedHost.GetRecordsAsync();

        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken))
            .Should().BeEquivalentTo([new { Id = recordId, ProjectId = projectId, EndedAt = endedAt }]);
    }

    /// <summary>専用のホストで本人のプロジェクト「開発」の記録を開始して終了し、そのホストを破棄しておきます。</summary>
    /// <returns>
    /// 開始と終了の成功を確認し、使ったホストを破棄し終えると、記録と所属先の識別子、終了の応答の終了時刻を返して完了します。
    /// </returns>
    async Task<(Guid RecordId, string ProjectId, DateTimeOffset EndedAt)>
        ArrangeForプロジェクトを指定して開始し終了した記録はアプリを作り直しても所属と終了時刻を保って取得できます()
    {
        using var host = CreateHost();
        var (recordId, projectId) = await Arrange開発の進行中の記録(host);
        using var endResponse = await host.EndAsync(recordId);
        endResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var endedRecord = await endResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        endedRecord.Should().NotBeNull();
        endedRecord.EndedAt.Should().NotBeNull();
        return (recordId, projectId, endedRecord.EndedAt.Value);
    }

    /// <summary>最初のホストで削除した記録が、新しいホストの一覧に現れず、残した記録だけを取得できることを確かめます。</summary>
    /// <returns>開始と終了と削除、ホストの作り直し、一覧の照合を終えると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact(Skip = "[記録の削除・再起動 1] 記録の削除をSQLiteへ保存するときに解除します。")]
    public async Task 削除した記録はアプリを作り直しても一覧に現れません()
    {
        var 残した記録 = await ArrangeFor削除した記録はアプリを作り直しても一覧に現れません();

        using var restartedHost = CreateHost();
        using var listResponse = await restartedHost.GetRecordsAsync();

        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken))
            .Should().Equal(残した記録);
    }

    /// <summary>専用のホストで本人の終了済みの記録を二件用意して一件だけを削除し、そのホストを破棄しておきます。</summary>
    /// <returns>削除の成功を確認し、使ったホストを破棄し終えると、削除せずに残した記録を返して完了します。</returns>
    async Task<TimeRecordResponse> ArrangeFor削除した記録はアプリを作り直しても一覧に現れません()
    {
        using var host = CreateHost();
        var deleted = await Arrange終了済みの記録(host);
        var remaining = await Arrange終了済みの記録(host);
        await Arrange記録の削除(host, deleted.Id);
        return remaining;
    }

    /// <summary>最初のホストで直近に削除した記録を、新しいホストで元に戻し、削除前の内容で取得できることを確かめます。</summary>
    /// <returns>開始と終了と削除、ホストの作り直し、復元と一覧の照合を終えると完了します。</returns>
    [Trait("Category", "Integration")]
    [Fact(Skip = "[記録の削除・再起動 2] 直近に削除した一件をSQLiteへ保存するときに解除します。")]
    public async Task 直近に削除した記録はアプリを作り直しても元に戻せます()
    {
        var 削除した記録 = await ArrangeFor直近に削除した記録はアプリを作り直しても元に戻せます();

        using var restartedHost = CreateHost();
        using var restoreResponse = await restartedHost.RestoreAsync(削除した記録.Id);
        using var listResponse = await restartedHost.GetRecordsAsync();

        restoreResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await listResponse.Content.ReadFromJsonAsync<TimeRecordResponse[]>(CancellationToken))
            .Should().Equal(削除した記録);
    }

    /// <summary>専用のホストで本人の終了済みの記録を一件用意して削除し、そのホストを破棄しておきます。</summary>
    /// <returns>削除の成功を確認し、使ったホストを破棄し終えると、削除前の内容の記録を返して完了します。</returns>
    async Task<TimeRecordResponse> ArrangeFor直近に削除した記録はアプリを作り直しても元に戻せます()
    {
        using var host = CreateHost();
        var deleted = await Arrange終了済みの記録(host);
        await Arrange記録の削除(host, deleted.Id);
        return deleted;
    }

    /// <summary>プロジェクト未指定の本人の記録を開始し、終了しておきます。</summary>
    /// <param name="host">開始と終了に使うホストです。呼び出し側が破棄します。</param>
    /// <returns>開始と終了の成功を確認し終えると、終了の応答の記録を返して完了します。</returns>
    static async Task<TimeRecordResponse> Arrange終了済みの記録(RecordApiHost host)
    {
        using var startResponse = await host.StartAsync();
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startedRecord = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        startedRecord.Should().NotBeNull();
        using var endResponse = await host.EndAsync(startedRecord.Id);
        endResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var endedRecord = await endResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        endedRecord.Should().NotBeNull();
        return endedRecord;
    }

    /// <summary>本人の記録を削除しておきます。</summary>
    /// <param name="host">削除に使うホストです。呼び出し側が破棄します。</param>
    /// <param name="recordId">削除する記録の識別子です。</param>
    /// <returns>削除の成功を確認し終えると完了します。</returns>
    static async Task Arrange記録の削除(RecordApiHost host, Guid recordId)
    {
        using var response = await host.DeleteAsync(recordId);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    /// <summary>このケースの保存先を使うAPIホストを新しく起動します。</summary>
    /// <returns>呼び出すたびに別のホストを返します。返したホストは呼び出し側が破棄します。</returns>
    RecordApiHost CreateHost() => new(HostConfiguration, SigningKey);

    /// <summary>本人のプロジェクト「開発」を登録し、そのプロジェクトの記録を開始して進行中のままにします。</summary>
    /// <param name="host">登録と開始に使うホストです。呼び出し側が破棄します。</param>
    /// <returns>開始の成功を確認し終えると、開始した記録と所属先の識別子を返して完了します。</returns>
    static async Task<(Guid RecordId, string ProjectId)> Arrange開発の進行中の記録(RecordApiHost host)
    {
        var projectId = host.RegisterProject("開発");
        using var startResponse = await host.StartAsync(projectId);
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startedRecord = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        startedRecord.Should().NotBeNull();
        return (startedRecord.Id, projectId);
    }

    /// <summary>共通の認証設定で独立したホストを起動し、本人の記録APIを呼び出します。</summary>
    sealed class RecordApiHost(WebApplicationFactory<Program> factory, AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
        : AuthenticatedEndpointTestBase(factory, signingKey)
    {
        /// <summary>同一オリジンから本人の作業記録を開始します。</summary>
        public Task<HttpResponseMessage> StartAsync() =>
            同一オリジンの認証済みPOST要求を送る("/api/time-records/start");

        /// <summary>同一オリジンから、指定したプロジェクトの本人の作業記録を開始します。</summary>
        /// <param name="projectId">記録先のプロジェクト識別子です。</param>
        /// <returns>開始の応答を受け取ると完了します。応答は呼び出し側が破棄します。</returns>
        public Task<HttpResponseMessage> StartAsync(string projectId) =>
            HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", 認証情報を用意する(), 同一オリジン,
                JsonContent.Create(new { projectId }));

        /// <summary>同一オリジンから、指定した本人の作業記録を終了します。</summary>
        /// <param name="recordId">終了する記録の識別子です。</param>
        /// <returns>終了の応答を受け取ると完了します。応答は呼び出し側が破棄します。</returns>
        public Task<HttpResponseMessage> EndAsync(Guid recordId) =>
            同一オリジンの認証済みPOST要求を送る($"/api/time-records/{recordId}/end");

        /// <summary>同一オリジンから、指定した本人の作業記録を削除します。</summary>
        /// <param name="recordId">削除する記録の識別子です。</param>
        /// <returns>削除の応答を受け取ると完了します。応答は呼び出し側が破棄します。</returns>
        public Task<HttpResponseMessage> DeleteAsync(Guid recordId) =>
            HTTP要求を送る(HttpMethod.Delete, $"/api/time-records/{recordId}", 認証情報を用意する(), 同一オリジン);

        /// <summary>同一オリジンから、直近に削除した本人の作業記録を元に戻します。</summary>
        /// <param name="recordId">元に戻す記録の識別子です。</param>
        /// <returns>復元の応答を受け取ると完了します。応答は呼び出し側が破棄します。</returns>
        public Task<HttpResponseMessage> RestoreAsync(Guid recordId) =>
            同一オリジンの認証済みPOST要求を送る($"/api/time-records/{recordId}/restore");

        /// <summary>このホストの保存先に、本人のプロジェクトを登録します。</summary>
        /// <param name="name">登録するプロジェクトの名前です。</param>
        /// <returns>登録したプロジェクトの識別子です。</returns>
        public string RegisterProject(string name)
        {
            using var scope = ConfiguredFactory.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<ProjectOperationsFactory>()
                .For(new(既定の利用者)).Register(name).Id;
        }

        /// <summary>本人の作業記録の一覧を要求します。</summary>
        public Task<HttpResponseMessage> GetRecordsAsync() =>
            HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する());
    }
}
