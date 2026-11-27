using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

public sealed class TimeRecordEndOperationTests
{
    static readonly DateTimeOffset 早い時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 中間の時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 遅い時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);
    readonly FakeTimeProvider timeProvider = new();
    readonly Mock<ITimeRecordRepository> state = new(MockBehavior.Strict);
    readonly TimeRecordEndOperation tested;

    public TimeRecordEndOperationTests()
    {
        state.Setup(it => it.Update(It.IsAny<TimeRecord>()));
        tested = new(timeProvider, state.Object);
    }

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
        var id = Guid.NewGuid();
        検索結果を設定する(id, new TimeRecord(id, startedAt, previousEndedAt));
        timeProvider.SetUtcNow(requestedAt);

        tested.Execute(id).Should().Be(new EndTimeRecordResult(id, startedAt, requestedAt));
    }

    [Theory]
    [MemberData(nameof(終了前の記録と要求時刻))]
    public void 指定した記録を終了するとその記録だけの更新を保存先に要求します(
        DateTimeOffset startedAt, DateTimeOffset? previousEndedAt, DateTimeOffset requestedAt)
    {
        var id = Guid.NewGuid();
        検索結果を設定する(id, new TimeRecord(id, startedAt, previousEndedAt));
        timeProvider.SetUtcNow(requestedAt);

        tested.Execute(id);

        更新要求を確認する(new TimeRecord(id, startedAt, requestedAt), Times.Once());
    }

    [Fact]
    public void 保存先にない記録の終了を要求するとTimeRecordNotFoundExceptionが投げられます()
    {
        var id = Guid.NewGuid();
        検索結果を設定する(id, null);

        var end = () => tested.Execute(id);

        end.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    [Fact]
    public void 存在しない識別子で終了を要求しても保存先へ更新を要求しません()
    {
        var timeRecord = TimeRecord.Start(早い時刻);
        var 存在しないID = Guid.NewGuid();
        検索結果を設定する(timeRecord.Id, timeRecord);
        検索結果を設定する(存在しないID, null);
        timeProvider.SetUtcNow(遅い時刻);

        // 終了要求の結果と独立して、保存済みの記録への影響を確認する。
        Record.Exception(() => tested.Execute(存在しないID));

        更新要求の総数を確認する(Times.Never());
    }

    void 検索結果を設定する(Guid id, TimeRecord? record) => state.Setup(it => it.Find(id)).Returns(record);

    void 更新要求を確認する(TimeRecord record, Times times)
    {
        state.Verify(it => it.Update(record), times);
        更新要求の総数を確認する(times);
    }

    void 更新要求の総数を確認する(Times times) => state.Verify(it => it.Update(It.IsAny<TimeRecord>()), times);
}
