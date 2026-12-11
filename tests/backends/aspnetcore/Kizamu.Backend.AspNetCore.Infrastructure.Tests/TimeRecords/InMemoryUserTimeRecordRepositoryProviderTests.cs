using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>利用者別のメモリ保存先が、本人の記録の再取得と他人の記録からの隔離を両立することを検証します。</summary>
public sealed class InMemoryUserTimeRecordRepositoryProviderTests
{
    /// <summary>同一利用者からの再取得や並行した追加でも保存先を共有するためのプロバイダーです。</summary>
    readonly InMemoryUserTimeRecordRepositoryProvider tested = new();
    /// <summary>一方の保存先を識別する利用者です。</summary>
    readonly User 本人 = new("first-user");
    /// <summary>他人の保存先が独立していることを確認するための別の所有者です。</summary>
    readonly User 別の利用者 = new("second-user");
    /// <summary>本人の保存先にだけ格納する記録です。</summary>
    readonly TimeRecord 本人の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);
    /// <summary>他人の保存先に残ることを独立に照合する記録です。</summary>
    readonly TimeRecord 別の利用者の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);

    /// <summary>初めて要求した利用者の保存先が空であることを確かめます。</summary>
    [Fact]
    public void 記録のない利用者の保存先を取得すると空の一覧が得られます()
    {
        tested.For(本人).All.Should().BeEmpty();
    }

    /// <summary>同じ本人識別子で保存先を取り直しても、先に追加した記録を取得できることを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者の保存先を取得すると以前に保存した記録が得られます()
    {
        tested.For(本人).Add(本人の記録);

        tested.For(new(本人.Id)).All.Should().Equal(本人の記録);
    }

    /// <summary>二人とも記録を持つとき、どちらの保存先にも他人の記録が含まれないことを確かめます。</summary>
    [Fact]
    public void 二人の利用者の保存先にはそれぞれ本人の記録だけが含まれます()
    {
        Arrange二人の保存済み記録();

        tested.For(本人).All.Should().Equal(本人の記録);
        tested.For(別の利用者).All.Should().Equal(別の利用者の記録);
    }

    /// <summary>他人の記録を指定しても本人の保存先では不在になり、双方の保存内容が変わらないことを確かめます。</summary>
    [Fact]
    public void 自分の記録を持つ利用者の保存先から他人の記録を更新することはできません()
    {
        Arrange二人の保存済み記録();
        var 終了時刻 = 本人の記録.StartedAt.AddHours(1);

        var 他人の記録を更新する =
            () => tested.For(別の利用者).Update(本人の記録.Id, it => it.End(終了時刻));

        他人の記録を更新する.Should().ThrowExactly<TimeRecordNotFoundException>();
        tested.For(本人).All.Should().Equal(本人の記録);
        tested.For(別の利用者).All.Should().Equal(別の利用者の記録);
    }

    /// <summary>同じ識別子で並行して保存先を取得・追加しても、全件を本人の一つの保存先から取得できることを確かめます。</summary>
    [Fact]
    public void 同じ識別子の利用者に並行して記録を追加するとすべて同じ保存先に残ります()
    {
        var 記録 = ArrangeFor同じ識別子の利用者に並行して記録を追加するとすべて同じ保存先に残ります(32);

        Parallel.ForEach(記録, record => tested.For(new("same-user")).Add(record));

        tested.For(new("same-user")).All.Should().BeEquivalentTo(記録);
    }

    /// <summary>並行して追加するための異なる識別子を持つ指定件数の記録を生成します。</summary>
    /// <param name="count">並行追加の対象として用意する記録の件数。</param>
    /// <returns>互いに異なる識別子を持ち、並行して追加できる進行中の記録群。</returns>
    static TimeRecord[] ArrangeFor同じ識別子の利用者に並行して記録を追加するとすべて同じ保存先に残ります(int count) =>
        [.. from _ in Enumerable.Range(0, count)
            select TimeRecord.Start(DateTimeOffset.UnixEpoch)];

    /// <summary>二人の利用者がそれぞれ本人の記録を保存済みである状態を用意します。</summary>
    void Arrange二人の保存済み記録()
    {
        tested.For(本人).Add(本人の記録);
        tested.For(別の利用者).Add(別の利用者の記録);
    }
}
