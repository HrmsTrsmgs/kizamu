using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

public sealed class TimeRecordOperationsTests
{
    static readonly DateTimeOffset 早い時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 中間の時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 遅い時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);
    readonly FakeTimeProvider timeProvider = new();
    readonly Mock<ITimeRecordRepository> repository = new(MockBehavior.Strict);
    readonly Mock<IProjectRepository> projects = new(MockBehavior.Strict);
    readonly TimeRecordOperations tested;
    readonly List<TimeRecord> 更新後の記録 = [];
    readonly List<TimeRecord> 追加された記録 = [];
    readonly TimeRecord 最初の記録 = TimeRecord.Start(早い時刻);
    readonly TimeRecord 次の記録 = TimeRecord.Start(中間の時刻);

    public TimeRecordOperationsTests() => tested = new(timeProvider, repository.Object, projects.Object);

    [Fact]
    public void 記録を二回開始するとそれぞれの開始時点の現在時刻が返ります()
    {
        記録の追加を受け付ける();
        timeProvider.SetUtcNow(早い時刻);
        tested.Start().StartedAt.Should().Be(早い時刻);

        timeProvider.SetUtcNow(中間の時刻);
        tested.Start().StartedAt.Should().Be(中間の時刻);
    }

    [Fact]
    public void 記録を開始するたびに返した識別子と開始時刻を持つ終了時刻未設定の記録を保存します()
    {
        記録の追加を受け付ける();
        timeProvider.SetUtcNow(早い時刻);

        var first = tested.Start();
        timeProvider.SetUtcNow(中間の時刻);
        var second = tested.Start();

        追加された記録.Should().Equal(
            new TimeRecord(first.Id, first.StartedAt, null),
            new TimeRecord(second.Id, second.StartedAt, null));
    }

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

        tested.End(記録.Id).Should().Be(new EndTimeRecordResult(記録.Id, startedAt, requestedAt));
        repository.ShouldHaveReceivedUpdateRequest(記録.Id, Times.Once());
        更新後の記録.Should().Equal(new TimeRecord(記録.Id, startedAt, requestedAt));
    }

    [Fact]
    public void 終了済みの記録の終了を要求すると終了済みの例外が投げられます()
    {
        var 記録 = new TimeRecord(Guid.NewGuid(), 早い時刻, 中間の時刻);
        保存済みの記録を用意する(記録);
        timeProvider.SetUtcNow(遅い時刻);

        var 終了する = () => tested.End(記録.Id);

        終了する.Should().ThrowExactly<Kizamu.Backend.AspNetCore.Application.TimeRecords.TimeRecordAlreadyEndedException>();
    }

    [Fact]
    public void 保存先にない記録の終了を要求するとTimeRecordNotFoundExceptionが投げられます()
    {
        var id = Guid.NewGuid();
        保存先に記録がない状態を用意する(id);

        var 終了する = () => tested.End(id);

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    [Fact]
    public void 保存した記録がなければ記録一覧は空です()
    {
        保存済みの一覧を用意する([]);

        tested.GetRecords().Should().BeEmpty();
    }

    [Fact]
    public void 記録一覧では記録中と終了済みの各記録の識別子と時刻を保存順に取得できます()
    {
        var 終了時刻 = 中間の時刻.AddHours(1);
        保存済みの一覧を用意する([次の記録.End(終了時刻), 最初の記録]);

        tested.GetRecords().Should().Equal(
            new GetTimeRecordResult(次の記録.Id, 中間の時刻, 終了時刻),
            new GetTimeRecordResult(最初の記録.Id, 早い時刻, null));
    }

    [Fact]
    public void 保存先の一覧が変わっても取得済みの読取結果は取得時点の記録を含みます()
    {
        保存先の一覧の変化を用意する([最初の記録], [最初の記録, 次の記録]);

        var 一覧 = tested.GetRecords();
        var 次の一覧 = tested.GetRecords();

        一覧.Should().Equal(new GetTimeRecordResult(最初の記録.Id, 早い時刻, null));
        次の一覧.Should().Equal(
            new GetTimeRecordResult(最初の記録.Id, 早い時刻, null),
            new GetTimeRecordResult(次の記録.Id, 中間の時刻, null));
    }

    void 保存先に記録がない状態を用意する(Guid id) =>
        repository.Setup(it => it.Update(id, It.IsAny<Func<TimeRecord, TimeRecord>>())).Throws<TimeRecordNotFoundException>();

    void 保存済みの一覧を用意する(IEnumerable<TimeRecord> records) =>
        repository.SetupGet(it => it.All).Returns(records);

    void 保存先の一覧の変化を用意する(IEnumerable<TimeRecord> before, IEnumerable<TimeRecord> after) =>
        repository.SetupSequence(it => it.All).Returns(before).Returns(after);

    void 記録の追加を受け付ける() =>
        repository.Setup(it => it.Add(It.IsAny<TimeRecord>()))
            .Callback<TimeRecord>(追加された記録.Add);

    void 保存済みの記録を用意する(TimeRecord record) =>
        repository.Setup(it => it.Update(record.Id, It.IsAny<Func<TimeRecord, TimeRecord>>()))
            .Returns((Guid _, Func<TimeRecord, TimeRecord> update) =>
            {
                var updated = update(record);
                更新後の記録.Add(updated);
                return updated;
            });
}

file static class TimeRecordRepositoryAssertions
{
    extension(Mock<ITimeRecordRepository> self)
    {
        /// <summary>指定した記録への更新要求の回数を検証します。</summary>
        public void ShouldHaveReceivedUpdateRequest(Guid recordId, Times times) =>
            self.Verify(it => it.Update(recordId, It.IsAny<Func<TimeRecord, TimeRecord>>()), times);
    }
}
