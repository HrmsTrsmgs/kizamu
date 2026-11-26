using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

public sealed class TimeRecordEndOperationTests
{
    static readonly DateTimeOffset 早い時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 中間の時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 遅い時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);
    readonly FakeTimeProvider timeProvider = new();
    readonly StubTimeRecordState state = new();
    readonly TimeRecordEndOperation tested;

    public TimeRecordEndOperationTests() => tested = new(timeProvider, state);

    public static TheoryData<DateTimeOffset, DateTimeOffset?, DateTimeOffset> 終了前の記録と要求時刻 =>
    [
        (早い時刻, null, 中間の時刻),
        (中間の時刻, null, 遅い時刻),
        (早い時刻, 中間の時刻, 遅い時刻),
    ];

    [Theory]
    [MemberData(nameof(終了前の記録と要求時刻))]
    public void 先に保存した記録を終了するとその識別子と開始時刻と今回の終了時刻が返ります(
        DateTimeOffset startedAt, DateTimeOffset? previousEndedAt, DateTimeOffset requestedAt)
    {
        var 最初の記録 = 検索対象を設定する(startedAt, previousEndedAt);
        timeProvider.SetUtcNow(requestedAt);

        tested.Execute(最初の記録.Id).Should().Be(new EndTimeRecordResult(最初の記録.Id, startedAt, requestedAt));
    }

    [Theory]
    [MemberData(nameof(終了前の記録と要求時刻))]
    public void 指定した記録を終了するとその記録だけの更新を保存先に要求します(
        DateTimeOffset startedAt, DateTimeOffset? previousEndedAt, DateTimeOffset requestedAt)
    {
        var 最初の記録 = 検索対象を設定する(startedAt, previousEndedAt);
        timeProvider.SetUtcNow(requestedAt);

        tested.Execute(最初の記録.Id);

        state.Updated.Should().Equal(new TimeRecord(最初の記録.Id, startedAt, requestedAt));
    }

    [Fact]
    public void 保存先にない記録の終了を要求するとTimeRecordNotFoundExceptionが投げられます()
    {
        var end = () => tested.Execute(Guid.NewGuid());

        end.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    [Fact]
    public void 存在しない識別子で終了を要求しても保存先へ更新を要求しません()
    {
        var timeRecord = TimeRecord.Start(早い時刻);
        state.FindRecord = id => id == timeRecord.Id ? timeRecord : null;
        timeProvider.SetUtcNow(遅い時刻);

        // 終了要求の結果と独立して、保存済みの記録への影響を確認する。
        Record.Exception(() => tested.Execute(Guid.NewGuid()));

        state.Updated.Should().BeEmpty();
    }

    TimeRecord 検索対象を設定する(DateTimeOffset startedAt, DateTimeOffset? endedAt)
    {
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt);
        state.FindRecord = id => id == record.Id ? record : null;
        return record;
    }
}
