using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

/// <summary>利用者別の記録保存先と時計が、ファクトリから返される操作に引き継がれることを検証します。</summary>
public sealed class TimeRecordOperationsFactoryTests
{
    /// <summary>保存済み記録の作成や時計を進めた場合の比較に使う基準時刻です。</summary>
    static readonly DateTimeOffset 操作時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>操作の作成後にも現在時刻を進められるテスト用の時計です。</summary>
    readonly FakeTimeProvider clock = new(操作時刻);
    /// <summary>利用者ごとに異なる記録の保存先を返すための代役です。</summary>
    readonly Mock<IUserTimeRecordRepositoryProvider> repositories = new(MockBehavior.Strict);
    /// <summary>利用者ごとのプロジェクト保存先を用意する代役です。</summary>
    readonly Mock<IUserProjectRepositoryProvider> projectRepositories = new(MockBehavior.Strict);
    /// <summary>上記の時計と保存先を使って利用者の記録操作を作成する検証対象です。</summary>
    readonly TimeRecordOperationsFactory tested;
    /// <summary>操作の作成と本人の保存先の識別に使う利用者です。</summary>
    readonly User 本人 = new("first-user");

    /// <summary>指定した操作だけを受け付ける本人の保存先です。</summary>
    readonly Mock<ITimeRecordRepository> repository = new(MockBehavior.Strict);

    /// <summary>このケースで使う時計と本人の保存先を共有するファクトリを用意します。</summary>
    public TimeRecordOperationsFactoryTests()
    {
        repositories.Setup(it => it.For(本人)).Returns(repository.Object);
        projectRepositories.Setup(it => it.For(本人)).Returns(Mock.Of<IProjectRepository>());
        tested = new(clock, repositories.Object, projectRepositories.Object);
    }

    /// <summary>二人の利用者から取得した操作で、それぞれの保存先にだけある記録が返ることを確かめます。</summary>
    [Fact]
    public void 利用者を指定するとその利用者の保存先を使う記録操作が得られます()
    {
        var 別の利用者 = new User("second-user");
        var (本人の記録, 別の利用者の記録) =
            ArrangeFor利用者を指定するとその利用者の保存先を使う記録操作が得られます(
                別の利用者, 操作時刻, 操作時刻.AddMinutes(30));

        tested.For(本人).GetRecords().Should().Equal(new GetTimeRecordResult(本人の記録.Id, 本人の記録.StartedAt, null));
        tested.For(別の利用者).GetRecords().Should().Equal(
            new GetTimeRecordResult(別の利用者の記録.Id, 別の利用者の記録.StartedAt, null));
    }

    /// <summary>本人と別の利用者の保存先からそれぞれ指定時刻に開始した記録を返すようにします。</summary>
    /// <param name="otherUser">本人と異なる保存先を割り当てる利用者。</param>
    /// <param name="startedAt">本人の保存先に用意する進行中記録の開始時刻。</param>
    /// <param name="otherStartedAt">別の利用者の保存先に用意する進行中記録の開始時刻。</param>
    /// <returns>本人の記録と別の利用者の記録の組。各操作の一覧結果の比較に使います。</returns>
    (TimeRecord OwnRecord, TimeRecord OtherRecord) ArrangeFor利用者を指定するとその利用者の保存先を使う記録操作が得られます(
        User otherUser, DateTimeOffset startedAt, DateTimeOffset otherStartedAt)
    {
        var otherRepository = new Mock<ITimeRecordRepository>(MockBehavior.Strict);
        repositories.Setup(it => it.For(otherUser)).Returns(otherRepository.Object);
        projectRepositories.Setup(it => it.For(otherUser)).Returns(Mock.Of<IProjectRepository>());
        return (Arrange一覧を返す保存先(repository, startedAt), Arrange一覧を返す保存先(otherRepository, otherStartedAt));
    }

    /// <summary>操作を作成した後に時計を進めると、開始結果には進めた後の時刻が入ることを確かめます。</summary>
    [Fact]
    public void 提供される記録操作はFactoryに指定した時計から現在時刻を取得します()
    {
        ArrangeFor提供される記録操作はFactoryに指定した時計から現在時刻を取得します();

        var operations = tested.For(本人);
        clock.Advance(TimeSpan.FromMinutes(30));

        operations.Start().StartedAt.Should().Be(操作時刻.AddMinutes(30));
    }

    /// <summary>指定した利用者について、作業の開始時に記録を一件追加できる保存先を用意します。</summary>
    void ArrangeFor提供される記録操作はFactoryに指定した時計から現在時刻を取得します() =>
        repository.Setup(it => it.Add(It.IsAny<TimeRecord>()));

    /// <summary>指定した保存先の一覧取得で、指定時刻から記録中の一件を返すようにします。</summary>
    /// <param name="repository">進行中の記録を一覧応答に設定する保存先のモック。</param>
    /// <param name="startedAt">一覧に用意する記録の開始時刻。</param>
    /// <returns>一覧に設定した進行中の作業記録。</returns>
    static TimeRecord Arrange一覧を返す保存先(Mock<ITimeRecordRepository> repository, DateTimeOffset startedAt)
    {
        var record = TimeRecord.Start(startedAt);
        repository.SetupGet(it => it.All).Returns([record]);

        return record;
    }
}
