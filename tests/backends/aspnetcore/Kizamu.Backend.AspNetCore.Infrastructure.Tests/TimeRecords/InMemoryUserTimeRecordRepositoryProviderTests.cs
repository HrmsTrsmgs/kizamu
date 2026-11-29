using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class InMemoryUserTimeRecordRepositoryProviderTests
{
    readonly InMemoryUserTimeRecordRepositoryProvider tested = new();
    readonly User 本人 = new("first-user");
    readonly User 別の利用者 = new("second-user");
    readonly TimeRecord 本人の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);
    readonly TimeRecord 別の利用者の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);

    [Fact]
    public void 記録のない利用者の保存先を取得すると空の一覧が得られます()
    {
        tested.For(本人).CopyAll().Should().BeEmpty();
    }

    [Fact]
    public void 同じ識別子の利用者の保存先を取得すると以前に保存した記録が得られます()
    {
        tested.For(本人).Add(本人の記録);

        tested.For(new(本人.Id)).CopyAll().Should().Equal(本人の記録);
    }

    [Fact]
    public void 二人の利用者の保存先にはそれぞれ本人の記録だけが含まれます()
    {
        二人の記録を保存する();

        tested.For(本人).CopyAll().Should().Equal(本人の記録);
        tested.For(別の利用者).CopyAll().Should().Equal(別の利用者の記録);
    }

    [Fact]
    public void 自分の記録を持つ利用者の保存先から他人の記録を更新することはできません()
    {
        二人の記録を保存する();
        var 終了時刻 = 本人の記録.StartedAt.AddHours(1);

        var 他人の記録を更新する = () =>
            tested.For(別の利用者).Update(本人の記録.Id, it => it.End(終了時刻));

        他人の記録を更新する.Should().ThrowExactly<TimeRecordNotFoundException>();
        tested.For(本人).CopyAll().Should().Equal(本人の記録);
        tested.For(別の利用者).CopyAll().Should().Equal(別の利用者の記録);
    }

    [Fact]
    public void 同じ識別子の利用者に並行して記録を追加するとすべて同じ保存先に残ります()
    {
        TimeRecord[] 記録 =
            [.. from _ in Enumerable.Range(0, 32)
                select TimeRecord.Start(DateTimeOffset.UnixEpoch)];

        Parallel.ForEach(記録, record => tested.For(new("same-user")).Add(record));

        tested.For(new("same-user")).CopyAll().Should().BeEquivalentTo(記録);
    }

    void 二人の記録を保存する()
    {
        tested.For(本人).Add(本人の記録);
        tested.For(別の利用者).Add(別の利用者の記録);
    }
}
