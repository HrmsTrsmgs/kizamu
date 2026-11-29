using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

public sealed class TimeRecordListOperationTests
{
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset 次の開始時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    readonly Mock<ITimeRecordRepository> repository = new(MockBehavior.Strict);
    readonly TimeRecordListOperation tested;
    readonly TimeRecord 最初の記録 = TimeRecord.Start(開始時刻);
    readonly TimeRecord 次の記録 = TimeRecord.Start(次の開始時刻);

    public TimeRecordListOperationTests() => tested = new(repository.Object);

    [Fact]
    public void 保存した記録がなければ記録一覧は空です()
    {
        repository.Setup(it => it.CopyAll()).Returns([]);

        tested.Execute().Should().BeEmpty();
    }

    [Fact]
    public void 記録一覧では記録中と終了済みの各記録の識別子と時刻を保存順に取得できます()
    {
        var 終了時刻 = 次の開始時刻.AddHours(1);
        repository.Setup(it => it.CopyAll()).Returns([次の記録.End(終了時刻), 最初の記録]);

        tested.Execute().Should().Equal(
            new GetTimeRecordResult(次の記録.Id, 次の開始時刻, 終了時刻),
            new GetTimeRecordResult(最初の記録.Id, 開始時刻, null));
    }

    [Fact]
    public void 保存先の一覧が変わっても取得済みの読取結果は取得時点の記録を含みます()
    {
        repository.SetupSequence(it => it.CopyAll())
            .Returns([最初の記録])
            .Returns([最初の記録, 次の記録]);

        var 一覧 = tested.Execute();
        var 次の一覧 = tested.Execute();

        一覧.Should().Equal(new GetTimeRecordResult(最初の記録.Id, 開始時刻, null));
        次の一覧.Should().Equal(
            new GetTimeRecordResult(最初の記録.Id, 開始時刻, null),
            new GetTimeRecordResult(次の記録.Id, 次の開始時刻, null));
    }
}
