using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>記録の削除の HTTP 応答と、成功・拒否の各場合に所有者の保存先に残る内容を検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class DeleteTimeRecordEndpointTests(
    WebApplicationFactory<Program> factory, AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>所有者が記録を削除すると、204 が返り、削除した記録だけが保存先からなくなることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 1] 記録の削除APIを追加するときに解除します。")]
    public async Task 記録を削除するとHTTPNoContentが返り所有者の記録からその記録だけがなくなります()
    {
        var 残す記録 = Arrange保存済みの記録(早い時刻, 遅い時刻);
        var 削除する記録 = Arrange保存済みの記録(早い時刻, 遅い時刻);

        using var response = await 同一オリジンから記録の削除を要求する(削除する記録.Id);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        保存先().All.Should().Equal(残す記録);
    }

    /// <summary>進行中の記録を削除すると、同じプロジェクトで新しい記録を始められることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 2] 記録の削除APIで進行中の記録を削除できるようにするときに解除します。")]
    public async Task 進行中の記録を削除した後は同じプロジェクトで新しい記録を開始できます()
    {
        var (進行中の記録, projectId) = ArrangeFor進行中の記録を削除した後は同じプロジェクトで新しい記録を開始できます();

        using var deleteResponse = await 同一オリジンから記録の削除を要求する(進行中の記録.Id);
        using var startResponse =
            await HTTP要求を送る(
                HttpMethod.Post, "/api/time-records/start", 認証情報を用意する(), 同一オリジン,
                JsonContent.Create(new { projectId }));

        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var 開始した記録 = await startResponse.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        開始した記録.Should().NotBeNull();
        保存先().All.Should().ContainSingle().Which.Id.Should().Be(開始した記録.Id);
    }

    /// <summary>既定の利用者が登録したプロジェクトに、進行中の記録が一件ある状態を用意します。</summary>
    /// <returns>進行中の記録と、その所属先の識別子。</returns>
    (TimeRecord Record, string ProjectId) ArrangeFor進行中の記録を削除した後は同じプロジェクトで新しい記録を開始できます()
    {
        var project =
            ConfiguredFactory.Services.GetRequiredService<ProjectOperationsFactory>()
                .For(new(既定の利用者)).Register("開発");
        var record = new TimeRecord(Guid.NewGuid(), 早い時刻, null, new Project("開発", project.Id));
        保存先().Add(record);
        return (record, project.Id);
    }

    /// <summary>他人の記録に対する削除要求が 404 になり、所有者の記録が残ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 3] 記録の削除APIで他人の記録を対象外にするときに、HTTP 1の後で解除します。")]
    public async Task 別の利用者が記録の削除を要求するとHTTPNotFoundが返り所有者の記録は変わりません()
    {
        var 所有者の記録 = Arrange保存済みの記録(早い時刻, 遅い時刻, "first-user");

        using var response = await 同一オリジンから記録の削除を要求する(所有者の記録.Id, user: "second-user");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        保存先("first-user").All.Should().Equal(所有者の記録);
    }

    /// <summary>本人の保存先に存在しない識別子を指定すると、削除要求が 404 になり、他の記録が残ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 4] 記録の削除APIで存在しない記録を扱うときに、HTTP 1の後で解除します。")]
    public async Task 所有者が保存先にない記録の削除を要求するとHTTPNotFoundが返り元の記録は変わりません()
    {
        var 保存済みの記録 = Arrange保存済みの記録(早い時刻, 遅い時刻);
        var 存在しないID = Guid.NewGuid();

        using var response = await 同一オリジンから記録の削除を要求する(存在しないID);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        保存先().All.Should().Equal(保存済みの記録);
    }

    /// <summary>認証情報がない削除要求が 401 になり、元の記録が残ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 5] 記録の削除APIに認証を適用するときに解除します。")]
    public async Task 認証情報なしで記録の削除を要求するとHTTPUnauthorizedが返り所有者の記録は変わりません()
    {
        var 所有者の記録 = Arrange保存済みの記録(早い時刻, 遅い時刻);

        using var response =
            await HTTP要求を送る(
                HttpMethod.Delete, $"/api/time-records/{所有者の記録.Id}", authorization: null, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        保存先().All.Should().Equal(所有者の記録);
    }

    /// <summary>認証済みでも別サイトからの削除要求には 403 が返り、記録が残ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 6] 記録の削除APIに要求元の制限を適用するときに解除します。")]
    public async Task 削除APIは同一オリジンでない要求にHTTPForbiddenを返し保存状態を変えません()
    {
        var 所有者の記録 = Arrange保存済みの記録(早い時刻, 遅い時刻);

        using var response =
            await HTTP要求を送る(
                HttpMethod.Delete, $"/api/time-records/{所有者の記録.Id}", 認証情報を用意する(), "cross-site");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        保存先().All.Should().Equal(所有者の記録);
    }
}
