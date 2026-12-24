using System.Text.Json.Serialization;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Api.Tests.Endpoints.TimeRecords;

/// <summary>作業記録の HTTP テストに、そのケースの時計と利用者ごとの保存先を用意します。</summary>
public abstract class TimeRecordEndpointTestBase : AuthenticatedEndpointTestBase
{
    /// <summary>作業の開始と終了を区別するための早い方の UTC 時刻です。</summary>
    protected static readonly DateTimeOffset 早い時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>終了要求の時刻や、開始順の異なる別の記録に使う UTC 時刻です。</summary>
    protected static readonly DateTimeOffset 遅い時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);

    /// <summary>開始・終了要求時のサーバー時刻をケースごとに指定する時計です。</summary>
    protected FakeTimeProvider TimeProvider { get; }

    /// <summary>記録の現在時刻が既定の早い時刻で、認証付き要求を送れるテストホストを用意します。</summary>
    /// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
    /// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
    protected TimeRecordEndpointTestBase(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey)
        : this(factory, signingKey, new FakeTimeProvider(早い時刻)) { }

    /// <summary>指定した時計でサーバーの記録時刻を制御できるテスト環境を用意します。</summary>
    /// <param name="factory">業務 API のテストホストを生成する共有ファクトリー。</param>
    /// <param name="signingKey">認証付き要求のテストに用いる署名鍵と公開鍵取得先を提供する共有フィクスチャ。</param>
    /// <param name="timeProvider">開始・終了要求時のサーバーの現在時刻を制御する時計。</param>
    TimeRecordEndpointTestBase(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey, FakeTimeProvider timeProvider)
        : base(factory, signingKey, services => services.AddSingleton<TimeProvider>(timeProvider))
    {
        TimeProvider = timeProvider;
    }

    /// <summary>テストホストが指定利用者に割り当てた保存先を取得します。</summary>
    /// <param name="user">取得する保存先に対応する利用者識別子。省略時は既定の利用者。</param>
    /// <returns>指定利用者の作業記録を格納する保存先。</returns>
    protected ITimeRecordRepository 保存先(string user = 既定の利用者) =>
        ConfiguredFactory.Services.GetRequiredService<IUserTimeRecordRepositoryProvider>().For(new(user));

    /// <summary>指定した利用者のトークンで一覧取得を要求します。</summary>
    /// <param name="user">一覧を取得する本人として認証する利用者識別子。省略時は既定の利用者。</param>
    /// <returns>HTTP 応答を返すタスク。応答の破棄は呼び出し側が行います。</returns>
    protected Task<HttpResponseMessage> 認証済みの一覧要求を送る(string user = 既定の利用者) =>
        HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する(user));

    /// <summary>同一オリジンから、指定した利用者として記録の削除を要求します。</summary>
    /// <param name="recordId">削除を要求する記録の識別子。</param>
    /// <param name="user">削除する本人として認証する利用者識別子。省略時は既定の利用者。</param>
    /// <returns>HTTP 応答を返すタスク。応答の破棄は呼び出し側が行います。</returns>
    protected Task<HttpResponseMessage> 同一オリジンから記録の削除を要求する(Guid recordId, string user = 既定の利用者) =>
        HTTP要求を送る(HttpMethod.Delete, $"/api/time-records/{recordId}", 認証情報を用意する(user), 同一オリジン);

    /// <summary>識別子と開始・終了時刻のすべてが JSON に含まれることを検査する応答型です。</summary>
    /// <param name="Id">作業記録の識別子。</param>
    /// <param name="StartedAt">記録の開始時刻。</param>
    /// <param name="EndedAt">終了時刻。記録中もキーは必須で、値が null になります。</param>
    /// <param name="ProjectId">所属先の識別子。プロジェクト未指定の場合は省略できます。</param>
    protected internal sealed record TimeRecordResponse(
        [property: JsonRequired] Guid Id,
        [property: JsonRequired] DateTimeOffset StartedAt,
        [property: JsonRequired] DateTimeOffset? EndedAt,
        string? ProjectId = null);

    /// <summary>指定した利用者が新しい識別子と指定の時刻を持つ記録を保存済みである状態を用意します。</summary>
    /// <param name="startedAt">保存済みとして用意する記録の開始時刻。</param>
    /// <param name="endedAt">記録の終了時刻。null なら進行中の記録として用意します。</param>
    /// <param name="user">追加先の利用者識別子。省略時は既定の利用者。</param>
    /// <returns>保存済みとして用意した記録。識別子を要求先や期待値に使えます。</returns>
    protected TimeRecord Arrange保存済みの記録(
        DateTimeOffset startedAt, DateTimeOffset? endedAt = null, string user = 既定の利用者)
    {
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt);
        保存先(user).Add(record);
        return record;
    }
}
