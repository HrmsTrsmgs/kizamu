using System.Net;
using AwesomeAssertions;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

/// <summary>削除した記録を元に戻す HTTP 応答と、成功・拒否の各場合に所有者の保存先に残る内容を検証します。</summary>
/// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
/// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class RestoreTimeRecordEndpointTests(
    WebApplicationFactory<Program> factory, AuthenticatedEndpointTestBase.SigningKeyFixture signingKey)
    : TimeRecordEndpointTestBase(factory, signingKey)
{
    /// <summary>直近に削除した記録を元に戻すと、204 が返り、削除前と同じ記録が保存先に戻ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 7] 記録の復元APIを追加するときに解除します。")]
    public async Task 削除した記録を元に戻すとHTTPNoContentが返り所有者の記録に戻ります()
    {
        var 削除した記録 = await Arrange削除した記録();

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{削除した記録.Id}/restore");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        保存先().All.Should().Equal(削除した記録);
    }

    /// <summary>後から別の記録を削除すると、先に削除した記録の復元要求が 404 になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 8] 復元の対象を直近の削除一件に限るときに、HTTP 7の後で解除します。")]
    public async Task 直近に削除した記録ではない記録の復元を要求するとHTTPNotFoundが返り記録は戻りません()
    {
        var 先に削除した記録 = await Arrange削除した記録();
        await Arrange削除した記録();

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{先に削除した記録.Id}/restore");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        保存先().All.Should().BeEmpty();
    }

    /// <summary>他人が削除した記録の復元要求が 404 になり、どちらの利用者にも記録が現れないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 9] 他人が削除した記録を復元の対象外にするときに、HTTP 7の後で解除します。")]
    public async Task 別の利用者が削除した記録の復元を要求するとHTTPNotFoundが返り記録は戻りません()
    {
        var 削除した記録 = await Arrange削除した記録("first-user");

        using var response =
            await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{削除した記録.Id}/restore", user: "second-user");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        保存先("first-user").All.Should().BeEmpty();
        保存先("second-user").All.Should().BeEmpty();
    }

    /// <summary>同じプロジェクトの記録と時間が重なる復元要求が 409 になり、既存の記録だけが残ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 10] 記録の復元APIで同じプロジェクトの記録との重なりを拒否するときに解除します。")]
    public async Task 同じプロジェクトの別の記録と時間が重なる記録の復元を要求するとHTTPConflictが返り既存の記録は変わりません()
    {
        var 開発 = new Project("開発", "development");
        var 削除した記録 = await Arrange削除した記録(project: 開発);
        var 重なる記録 = new TimeRecord(Guid.NewGuid(), 早い時刻.AddMinutes(30), null, 開発);
        保存先().Add(重なる記録);

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{削除した記録.Id}/restore");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        保存先().All.Should().Equal(重なる記録);
    }

    /// <summary>認証情報がない復元要求が 401 になり、記録が戻らないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 11] 記録の復元APIに認証を適用するときに解除します。")]
    public async Task 認証情報なしで記録の復元を要求するとHTTPUnauthorizedが返り記録は戻りません()
    {
        var 削除した記録 = await Arrange削除した記録();

        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, $"/api/time-records/{削除した記録.Id}/restore", authorization: null, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        保存先().All.Should().BeEmpty();
    }

    /// <summary>認証済みでも別サイトからの復元要求には 403 が返り、記録が戻らないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・HTTP 12] 記録の復元APIに要求元の制限を適用するときに解除します。")]
    public async Task 復元APIは同一オリジンでない要求にHTTPForbiddenを返し保存状態を変えません()
    {
        var 削除した記録 = await Arrange削除した記録();

        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, $"/api/time-records/{削除した記録.Id}/restore", 認証情報を用意する(), "cross-site");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        保存先().All.Should().BeEmpty();
    }

    /// <summary>早い時刻から遅い時刻までの終了済みの記録を保存し、削除APIで削除しておきます。</summary>
    /// <param name="user">記録を所有し、削除する利用者。省略時は既定の利用者。</param>
    /// <param name="project">記録の所属先。省略時はプロジェクト未指定です。</param>
    /// <returns>削除の成功を確認し終えると、削除前の内容の記録を返して完了します。</returns>
    async Task<TimeRecord> Arrange削除した記録(string user = 既定の利用者, Project? project = null)
    {
        var record = new TimeRecord(Guid.NewGuid(), 早い時刻, 遅い時刻, project);
        保存先(user).Add(record);
        using var response = await 同一オリジンから記録の削除を要求する(record.Id, user);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        return record;
    }
}
