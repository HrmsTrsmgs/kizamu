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

    public TimeRecordEndOperationTests() => tested = new(timeProvider, state.Object);

    public static TheoryData<DateTimeOffset, DateTimeOffset> 記録中の開始時刻と要求時刻 =>
    [
        (早い時刻, 中間の時刻),
        (中間の時刻, 遅い時刻),
    ];

    [Theory]
    [MemberData(nameof(記録中の開始時刻と要求時刻))]
    public void 先に保存した記録を終了するとその識別子と開始時刻と今回の終了時刻が返ります(
        DateTimeOffset startedAt, DateTimeOffset requestedAt)
    {
        var 記録 = new TimeRecord(Guid.NewGuid(), startedAt, null);
        保存済みの記録を用意する(記録);
        timeProvider.SetUtcNow(requestedAt);

        tested.Execute(記録.Id).Should().Be(new EndTimeRecordResult(記録.Id, startedAt, requestedAt));
        更新要求を確認する(記録.Id, Times.Once());
    }

    [Fact]
    public void 終了済みの記録の終了を要求すると終了済みの例外が投げられます()
    {
        var 記録 = new TimeRecord(Guid.NewGuid(), 早い時刻, 中間の時刻);
        保存済みの記録を用意する(記録);
        timeProvider.SetUtcNow(遅い時刻);

        var 終了する = () => tested.Execute(記録.Id);

        終了する.Should().ThrowExactly<Kizamu.Backend.AspNetCore.Application.TimeRecords.TimeRecordAlreadyEndedException>();
    }

    [Fact]
    public void 保存先にない記録の終了を要求するとTimeRecordNotFoundExceptionが投げられます()
    {
        var id = Guid.NewGuid();
        不在の記録を用意する(id);

        var 終了する = () => tested.Execute(id);

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    void 保存済みの記録を用意する(TimeRecord record) =>
        state.Setup(it => it.Update(record.Id, It.IsAny<Func<TimeRecord, TimeRecord>>()))
            .Returns((Guid _, Func<TimeRecord, TimeRecord> update) => update(record));

    void 不在の記録を用意する(Guid id) =>
        state.Setup(it => it.Update(id, It.IsAny<Func<TimeRecord, TimeRecord>>())).Throws<TimeRecordNotFoundException>();

    void 更新要求を確認する(Guid id, Times times) =>
        state.Verify(it => it.Update(id, It.IsAny<Func<TimeRecord, TimeRecord>>()), times);
}
