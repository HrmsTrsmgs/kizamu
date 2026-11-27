using System.Collections.Concurrent;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class TimeRecordOperationsFactoryTests
{
    readonly TimeRecordOperationsFactory tested;
    readonly TimeRecordOperations 本人の記録;
    readonly TimeRecordOperations 別の利用者の記録;

    public TimeRecordOperationsFactoryTests()
    {
        tested = new(new FakeTimeProvider(), new InMemoryUserTimeRecordRepositoryProvider());
        本人の記録 = tested.For(new("first-user"));
        別の利用者の記録 = tested.For(new("second-user"));
    }

    [Fact]
    public void 利用者ごとの記録一覧には取得時点までの本人の記録だけが保存順に含まれます()
    {
        var 最初の記録 = 本人の記録.Start();
        var 一覧 = 本人の記録.GetRecords();
        var 別の利用者が開始した記録 = 別の利用者の記録.Start();
        var 次の記録 = tested.For(new("first-user")).Start();

        一覧.Select(it => it.Id).Should().Equal(最初の記録.Id);
        本人の記録.GetRecords().Select(it => it.Id).Should().Equal(最初の記録.Id, 次の記録.Id);
        別の利用者の記録.GetRecords().Select(it => it.Id).Should().Equal(別の利用者が開始した記録.Id);
    }

    [Fact]
    public void 自分の記録を持つ利用者が他人の記録を終了しようとすると対象が見つからず元の記録が残ります()
    {
        var 他人の記録 = 本人の記録.Start();
        別の利用者の記録.Start();

        var 終了する = () => 別の利用者の記録.End(他人の記録.Id);

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
        本人の記録.GetRecords().Should().Equal(new GetTimeRecordResult(他人の記録.Id, 他人の記録.StartedAt, null));
    }

    [Fact]
    public void 同じ記録を並行して終了すると一方だけが成功し成功した要求の終了時刻が保存されます()
    {
        var provider = new InMemoryUserTimeRecordRepositoryProvider();
        var user = new User("first-user");
        var clock = new FakeTimeProvider(DateTimeOffset.UnixEpoch);
        var first = new TimeRecordOperationsFactory(clock, provider).For(user);
        var second = new TimeRecordOperationsFactory(
            new FakeTimeProvider(DateTimeOffset.UnixEpoch.AddHours(1)), provider).For(user);
        var 記録 = first.Start();
        clock.Advance(TimeSpan.FromMinutes(30));
        var results = new ConcurrentBag<EndTimeRecordResult>();
        var errors = new ConcurrentBag<Exception>();

        Parallel.ForEach([first, second], it =>
        {
            var error = Record.Exception(() => results.Add(it.End(記録.Id)));
            if (error is not null)
                errors.Add(error);
        });

        var 終了結果 = results.Should().ContainSingle().Which;
        errors.Should().ContainSingle().Which.Should().BeOfType<Kizamu.Backend.AspNetCore.Application.TimeRecords.TimeRecordAlreadyEndedException>();
        first.GetRecords().Should().Equal(new GetTimeRecordResult(記録.Id, 記録.StartedAt, 終了結果.EndedAt));
    }

    [Fact]
    public void 記録を開始していない利用者が一覧を取得すると空の一覧が返ります()
    {
        本人の記録.GetRecords().Should().BeEmpty();
    }

    [Fact]
    public void 記録を開始していない利用者が終了を要求すると対象が見つからないことが通知されます()
    {
        var 終了する = () => 本人の記録.End(Guid.NewGuid());

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
    }
}
