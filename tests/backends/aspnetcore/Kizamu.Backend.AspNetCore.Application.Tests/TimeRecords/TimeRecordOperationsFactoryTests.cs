using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

public sealed class TimeRecordOperationsFactoryTests
{
    static readonly DateTimeOffset 操作時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    readonly FakeTimeProvider clock = new(操作時刻);
    readonly Mock<IUserTimeRecordRepositoryProvider> repositories = new(MockBehavior.Strict);
    readonly Mock<IUserProjectRepositoryProvider> projectRepositories = new(MockBehavior.Strict);
    readonly TimeRecordOperationsFactory tested;

    public TimeRecordOperationsFactoryTests() => tested = new(clock, repositories.Object, projectRepositories.Object);

    [Fact]
    public void 利用者を指定するとその利用者の保存先を使う記録操作が得られます()
    {
        var 本人 = new User("first-user");
        var 別の利用者 = new User("second-user");
        var 本人の記録 = TimeRecord.Start(操作時刻);
        var 別の利用者の記録 = TimeRecord.Start(操作時刻.AddMinutes(30));
        一覧を返す保存先を設定する(本人, 本人の記録);
        一覧を返す保存先を設定する(別の利用者, 別の利用者の記録);

        tested.For(本人).GetRecords().Should().Equal(new GetTimeRecordResult(本人の記録.Id, 本人の記録.StartedAt, null));
        tested.For(別の利用者).GetRecords().Should().Equal(
            new GetTimeRecordResult(別の利用者の記録.Id, 別の利用者の記録.StartedAt, null));
    }

    [Fact]
    public void 提供される記録操作はFactoryに指定した時計から現在時刻を取得します()
    {
        var 利用者 = new User("first-user");
        記録を追加できる保存先を設定する(利用者);
        var operations = tested.For(利用者);
        clock.Advance(TimeSpan.FromMinutes(30));

        operations.Start().StartedAt.Should().Be(操作時刻.AddMinutes(30));
    }

    void 記録を追加できる保存先を設定する(User user)
    {
        var repository = new Mock<ITimeRecordRepository>(MockBehavior.Strict);
        repository.Setup(it => it.Add(It.IsAny<TimeRecord>()));
        repositories.Setup(it => it.For(user)).Returns(repository.Object);
        projectRepositories.Setup(it => it.For(user)).Returns(Mock.Of<IProjectRepository>());
    }

    void 一覧を返す保存先を設定する(User user, TimeRecord record)
    {
        var repository = new Mock<ITimeRecordRepository>(MockBehavior.Strict);
        repository.SetupGet(it => it.All).Returns([record]);
        repositories.Setup(it => it.For(user)).Returns(repository.Object);
        projectRepositories.Setup(it => it.For(user)).Returns(Mock.Of<IProjectRepository>());
    }
}
