using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>記録終了の HTTP 応答と、成功・拒否の各場合に所有者の保存先に残る内容を検証します。</summary>
[Collection<AuthenticatedEndpointTestCollection>]
public sealed class EndTimeRecordEndpointTests : TimeRecordEndpointTestBase
{
    /// <summary>終了を要求する通常の進行中の記録です。</summary>
    readonly TimeRecord 開始済みの記録 = new(Guid.NewGuid(), 早い時刻, null);

    /// <summary>終了要求時の時計を通常の終了時刻に合わせます。</summary>
    public EndTimeRecordEndpointTests(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey)
        : base(factory, signingKey) => TimeProvider.SetUtcNow(遅い時刻);

    /// <summary>認証情報がない場合と期限切れの場合に、終了要求が 401 になり元の記録が残ることを確かめます。</summary>
    /// <param name="期限切れの認証情報を送る">true なら期限切れのトークンを送信し、false なら認証情報を省きます。</param>
    [Theory]
    [InlineData(false, Label = "認証情報なし")]
    [InlineData(true, Label = "期限切れの認証情報")]
    public async Task 有効な認証情報なしで記録の終了を要求するとHTTPUnauthorizedが返り所有者の記録は変わりません(
        bool 期限切れの認証情報を送る)
    {
        Arrange開始済みの記録();
        var authorization =
            期限切れの認証情報を送る
                ? 認証情報を用意する(expiresAt: DateTimeOffset.UtcNow.AddHours(-1))
                : null;

        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, $"/api/time-records/{開始済みの記録.Id}/end", authorization, secFetchSite: 同一オリジン);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        保存先().All.Should().Equal(開始済みの記録);
    }

    /// <summary>他人の記録に対する終了要求が 404 になり、所有者の記録は未終了のまま残ることを確かめます。</summary>
    [Fact]
    public async Task 別の利用者が記録の終了を要求するとHTTPNotFoundが返り所有者の記録は変わりません()
    {
        Arrange開始済みの記録("first-user");

        using var response =
            await 同一オリジンの認証済みPOST要求を送る(
                $"/api/time-records/{開始済みの記録.Id}/end", user: "second-user");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        保存先("first-user").All.Should().Equal(開始済みの記録);
    }

    /// <summary>本人の保存先に存在しない識別子を指定すると、終了要求が 404 になることを確かめます。</summary>
    [Fact]
    public async Task 所有者が保存先にない記録の終了を要求するとHTTPNotFoundが返ります()
    {
        Arrange開始済みの記録();
        var 存在しないID = Guid.NewGuid();

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{存在しないID}/end");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>所有者が記録を終了すると、200 と元の識別子・開始時刻および今回の終了時刻が返ることを確かめます。</summary>
    [Fact]
    public async Task 記録を終了するとHTTPOKと終了した作業記録のJSONが返されます()
    {
        Arrange開始済みの記録();

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{開始済みの記録.Id}/end");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TimeRecordResponse>(CancellationToken);
        body.Should().Be(new TimeRecordResponse(開始済みの記録.Id, 早い時刻, 遅い時刻));
    }

    /// <summary>同じ記録への二度目の終了要求が 409 になり、元の終了時刻と他の記録を保つことを確かめます。</summary>
    [Fact]
    public async Task 終了済みの記録の終了を再び要求するとHTTPConflictが返り保存済みの記録は変わりません()
    {
        var (終了済みの記録, 別の記録) =
            ArrangeFor終了済みの記録の終了を再び要求するとHTTPConflictが返り保存済みの記録は変わりません(
                endedAt: 遅い時刻, requestedAt: 遅い時刻.AddMinutes(30));

        using var response = await 同一オリジンの認証済みPOST要求を送る($"/api/time-records/{終了済みの記録.Id}/end");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        保存先().All.Should().BeEquivalentTo([終了済みの記録, 別の記録]);
    }

    /// <summary>終了済みの記録と別の進行中の記録を保存し、再終了を要求する時刻を合わせます。</summary>
    (TimeRecord EndedRecord, TimeRecord OtherRecord)
        ArrangeFor終了済みの記録の終了を再び要求するとHTTPConflictが返り保存済みの記録は変わりません(
            DateTimeOffset endedAt,
            DateTimeOffset requestedAt)
    {
        var ended = Arrange保存済みの記録(早い時刻, endedAt);
        var other = Arrange保存済みの記録(早い時刻.AddMinutes(30));
        TimeProvider.SetUtcNow(requestedAt);
        return (ended, other);
    }

    /// <summary>認証済みでも別サイトからの終了要求には 403 が返り、記録が更新されないことを確かめます。</summary>
    [Fact]
    public async Task 終了APIも同一オリジンでない要求にHTTPForbiddenを返し保存状態を変えません()
    {
        Arrange開始済みの記録();

        using var response =
            await HTTP要求を送る(
                HttpMethod.Post, $"/api/time-records/{開始済みの記録.Id}/end", 認証情報を用意する(), "cross-site");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        保存先().All.Should().Equal(開始済みの記録);
    }

    /// <summary>通常の進行中の記録を指定した利用者の保存先に追加します。</summary>
    void Arrange開始済みの記録(string user = 既定の利用者) => 保存先(user).Add(開始済みの記録);
}
