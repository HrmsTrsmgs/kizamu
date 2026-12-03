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

    /// <summary>各ケース専用の時計を用意し、認証済みのホストへ接続します。</summary>
    protected TimeRecordEndpointTestBase(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey)
        : this(factory, signingKey, new FakeTimeProvider()) { }

    /// <summary>HTTP ホストが使用する時計と、テストで操作する時計を同じインスタンスにそろえます。</summary>
    TimeRecordEndpointTestBase(WebApplicationFactory<Program> factory, SigningKeyFixture signingKey, FakeTimeProvider timeProvider)
        : base(factory, signingKey, services => services.AddSingleton<TimeProvider>(timeProvider))
    {
        TimeProvider = timeProvider;
    }

    /// <summary>テストホストが指定利用者に割り当てた保存先を取得します。</summary>
    protected ITimeRecordRepository 保存先(string user = 既定の利用者) =>
        ConfiguredFactory.Services.GetRequiredService<IUserTimeRecordRepositoryProvider>().For(new(user));

    /// <summary>指定した利用者のトークンで一覧取得を要求します。</summary>
    protected Task<HttpResponseMessage> 認証済みの一覧要求を送る(string user = 既定の利用者) =>
        HTTP要求を送る(HttpMethod.Get, "/api/time-records", 認証情報を用意する(user));

    /// <summary>識別子と開始・終了時刻のすべてが JSON に含まれることを検査する応答型です。</summary>
    /// <param name="Id">作業記録の識別子。</param>
    /// <param name="StartedAt">記録の開始時刻。</param>
    /// <param name="EndedAt">終了時刻。記録中もキーは必須で、値が null になります。</param>
    protected sealed record TimeRecordResponse(
        [property: JsonRequired] Guid Id,
        [property: JsonRequired] DateTimeOffset StartedAt,
        [property: JsonRequired] DateTimeOffset? EndedAt);

    /// <summary>指定した利用者の保存先に新しい識別子の記録を直接追加し、追加した記録を返します。</summary>
    protected TimeRecord Arrange保存済みの記録(
        DateTimeOffset startedAt, DateTimeOffset? endedAt = null, string user = 既定の利用者)
    {
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt);
        保存先(user).Add(record);
        return record;
    }

    /// <summary>終了前の記録を保存し、次の終了要求が指定時刻に処理されるよう時計を合わせます。</summary>
    protected TimeRecord Arrange終了対象の記録(
        DateTimeOffset startedAt, DateTimeOffset endRequestedAt, string user = 既定の利用者)
    {
        var startedRecord = Arrange保存済みの記録(startedAt, user: user);
        TimeProvider.SetUtcNow(endRequestedAt);
        return startedRecord;
    }
}
