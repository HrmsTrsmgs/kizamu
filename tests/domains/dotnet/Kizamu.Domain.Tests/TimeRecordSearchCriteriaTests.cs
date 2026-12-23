using AwesomeAssertions;
using Kizamu.Domain;

namespace Kizamu.Domain.Tests;

/// <summary>期間の境界、所属の照合、条件の組み合わせによって、記録が検索に一致するかどうかを検証します。</summary>
public sealed class TimeRecordSearchCriteriaTests
{
    /// <summary>検索する期間の始まりです。この時刻に開始した記録は期間に含まれます。</summary>
    static readonly DateTimeOffset 期間の始まり = DateTimeOffset.Parse("2026-08-01T00:00:00Z");
    /// <summary>検索する期間の終わりです。この時刻に開始した記録は期間に含まれません。</summary>
    static readonly DateTimeOffset 期間の終わり = DateTimeOffset.Parse("2026-08-02T00:00:00Z");
    /// <summary>期間の境界から離れた、期間内の開始時刻です。</summary>
    static readonly DateTimeOffset 期間内の時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");

    /// <summary>検索で指定する通常のプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>開発とは識別子が異なるプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");
    /// <summary>まだ何も絞り込んでいない検索条件です。</summary>
    readonly TimeRecordSearchCriteria tested = new();

    /// <summary>期間の両端と開発のプロジェクトをすべて指定した検索条件です。</summary>
    TimeRecordSearchCriteria 期間内の開発 =>
        tested.StartedFrom(期間の始まり).StartedBefore(期間の終わり).BelongingTo(開発);

    /// <summary>条件を指定しない検索は記録に一致します。</summary>
    [Fact]
    public void 条件を指定しない検索は記録に一致します()
    {
        tested.Matches(Arrange記録()).Should().BeTrue();
    }

    /// <summary>期間の始まりより前に開始した記録は検索に一致しません。</summary>
    [Fact]
    public void 期間の始まりより前に開始した記録は検索に一致しません()
    {
        var 直前の記録 = Arrange記録(期間の始まり.AddTicks(-1));

        tested.StartedFrom(期間の始まり).Matches(直前の記録).Should().BeFalse();
    }

    /// <summary>期間の始まりちょうどに開始した記録は検索に一致します。</summary>
    [Fact]
    public void 期間の始まりちょうどに開始した記録は検索に一致します()
    {
        tested.StartedFrom(期間の始まり).Matches(Arrange記録(期間の始まり)).Should().BeTrue();
    }

    /// <summary>期間の終わりちょうどに開始した記録は検索に一致しません。</summary>
    [Fact]
    public void 期間の終わりちょうどに開始した記録は検索に一致しません()
    {
        tested.StartedBefore(期間の終わり).Matches(Arrange記録(期間の終わり)).Should().BeFalse();
    }

    /// <summary>期間の終わりの直前に開始した記録は期間を過ぎて終了していても検索に一致します。</summary>
    [Fact]
    public void 期間の終わりの直前に開始した記録は期間を過ぎて終了していても検索に一致します()
    {
        var 期間をまたぐ記録 = TimeRecord.Start(期間の終わり.AddTicks(-1)).End(期間の終わり.AddHours(1));

        tested.StartedBefore(期間の終わり).Matches(期間をまたぐ記録).Should().BeTrue();
    }

    /// <summary>プロジェクトを指定せずに期間の始まりを加えてもプロジェクトに属する記録は検索に一致します。</summary>
    [Fact(Skip = "記録検索・C#のDomain 28: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを指定せずに期間の始まりを加えてもプロジェクトに属する記録は検索に一致します()
    {
        tested.StartedFrom(期間の始まり).Matches(Arrange記録(project: 開発)).Should().BeTrue();
    }

    /// <summary>プロジェクトを指定せずに期間の終わりを加えてもプロジェクトに属する記録は検索に一致します。</summary>
    [Fact(Skip = "記録検索・C#のDomain 29: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロジェクトを指定せずに期間の終わりを加えてもプロジェクトに属する記録は検索に一致します()
    {
        tested.StartedBefore(期間の終わり).Matches(Arrange記録(project: 開発)).Should().BeTrue();
    }

    /// <summary>プロジェクトを指定すると別のプロジェクトの記録は検索に一致しません。</summary>
    [Fact]
    public void プロジェクトを指定すると別のプロジェクトの記録は検索に一致しません()
    {
        tested.BelongingTo(開発).Matches(Arrange記録(project: 調査)).Should().BeFalse();
    }

    /// <summary>指定したプロジェクトと識別子が同じなら名前が違っていても記録は検索に一致します。</summary>
    [Fact]
    public void 指定したプロジェクトと識別子が同じなら名前が違っていても記録は検索に一致します()
    {
        var 改名前の開発 = new Project("改名前の開発", "development");

        tested.BelongingTo(開発).Matches(Arrange記録(project: 改名前の開発)).Should().BeTrue();
    }

    /// <summary>プロジェクトを指定すると所属のない記録は検索に一致しません。</summary>
    [Fact]
    public void プロジェクトを指定すると所属のない記録は検索に一致しません()
    {
        tested.BelongingTo(開発).Matches(Arrange記録()).Should().BeFalse();
    }

    /// <summary>未指定を指定するとプロジェクトに属する記録は検索に一致しません。</summary>
    [Fact]
    public void 未指定を指定するとプロジェクトに属する記録は検索に一致しません()
    {
        tested.BelongingTo(null).Matches(Arrange記録(project: 開発)).Should().BeFalse();
    }

    /// <summary>未指定を指定すると所属のない記録は検索に一致します。</summary>
    [Fact]
    public void 未指定を指定すると所属のない記録は検索に一致します()
    {
        tested.BelongingTo(null).Matches(Arrange記録()).Should().BeTrue();
    }

    /// <summary>未指定を指定すると識別子のないプロジェクトに属する記録は検索に一致しません。</summary>
    [Fact]
    public void 未指定を指定すると識別子のないプロジェクトに属する記録は検索に一致しません()
    {
        var 識別子のないプロジェクト = new Project("開発");

        tested.BelongingTo(null).Matches(Arrange記録(project: 識別子のないプロジェクト)).Should().BeFalse();
    }

    /// <summary>期間内に開始していても別のプロジェクトの記録は検索に一致しません。</summary>
    [Fact]
    public void 期間内に開始していても別のプロジェクトの記録は検索に一致しません()
    {
        期間内の開発.Matches(Arrange記録(project: 調査)).Should().BeFalse();
    }

    /// <summary>指定したプロジェクトの記録でも期間の前に開始していれば検索に一致しません。</summary>
    [Fact]
    public void 指定したプロジェクトの記録でも期間の前に開始していれば検索に一致しません()
    {
        期間内の開発.Matches(Arrange記録(期間の始まり.AddHours(-1), 開発)).Should().BeFalse();
    }

    /// <summary>指定したプロジェクトで期間内に開始した記録は記録中でも検索に一致します。</summary>
    [Fact]
    public void 指定したプロジェクトで期間内に開始した記録は記録中でも検索に一致します()
    {
        期間内の開発.Matches(TimeRecord.Start(期間内の時刻, 開発)).Should().BeTrue();
    }

    /// <summary>検索条件にプロジェクトを加えても元の検索条件は絞り込まれません。</summary>
    [Fact]
    public void 検索条件にプロジェクトを加えても元の検索条件は絞り込まれません()
    {
        _ = tested.BelongingTo(開発);

        tested.Matches(Arrange記録(project: 調査)).Should().BeTrue();
    }

    /// <summary>指定したプロジェクトの記録でも期間の終わりちょうどに開始していれば検索に一致しません。</summary>
    [Fact]
    public void 指定したプロジェクトの記録でも期間の終わりちょうどに開始していれば検索に一致しません()
    {
        期間内の開発.Matches(Arrange記録(期間の終わり, 開発)).Should().BeFalse();
    }

    /// <summary>期間の終わりを指定した後に始まりを加えても終わりの条件は保たれます。</summary>
    [Fact]
    public void 期間の終わりを指定した後に始まりを加えても終わりの条件は保たれます()
    {
        tested.StartedBefore(期間の終わり).StartedFrom(期間の始まり).Matches(Arrange記録(期間の終わり)).Should().BeFalse();
    }

    /// <summary>プロジェクトを指定した後に期間の始まりを加えてもプロジェクトの条件は保たれます。</summary>
    [Fact]
    public void プロジェクトを指定した後に期間の始まりを加えてもプロジェクトの条件は保たれます()
    {
        tested.BelongingTo(開発).StartedFrom(期間の始まり).Matches(Arrange記録(project: 調査)).Should().BeFalse();
    }

    /// <summary>プロジェクトを指定した後に期間の始まりを加えてもそのプロジェクトの記録は検索に一致します。</summary>
    [Fact]
    public void プロジェクトを指定した後に期間の始まりを加えてもそのプロジェクトの記録は検索に一致します()
    {
        tested.BelongingTo(開発).StartedFrom(期間の始まり).Matches(Arrange記録(project: 開発)).Should().BeTrue();
    }

    /// <summary>プロジェクトを指定した後に期間の終わりを加えてもプロジェクトの条件は保たれます。</summary>
    [Fact]
    public void プロジェクトを指定した後に期間の終わりを加えてもプロジェクトの条件は保たれます()
    {
        tested.BelongingTo(開発).StartedBefore(期間の終わり).Matches(Arrange記録(project: 調査)).Should().BeFalse();
    }

    /// <summary>プロジェクトを指定した後に期間の終わりを加えてもそのプロジェクトの記録は検索に一致します。</summary>
    [Fact]
    public void プロジェクトを指定した後に期間の終わりを加えてもそのプロジェクトの記録は検索に一致します()
    {
        tested.BelongingTo(開発).StartedBefore(期間の終わり).Matches(Arrange記録(project: 開発)).Should().BeTrue();
    }

    /// <summary>未指定を指定した後に期間の始まりを加えてもプロジェクトに属する記録は検索に一致しません。</summary>
    [Fact]
    public void 未指定を指定した後に期間の始まりを加えてもプロジェクトに属する記録は検索に一致しません()
    {
        tested.BelongingTo(null).StartedFrom(期間の始まり).Matches(Arrange記録(project: 開発)).Should().BeFalse();
    }

    /// <summary>未指定を指定した後に期間の始まりを加えても所属のない記録は検索に一致します。</summary>
    [Fact]
    public void 未指定を指定した後に期間の始まりを加えても所属のない記録は検索に一致します()
    {
        tested.BelongingTo(null).StartedFrom(期間の始まり).Matches(Arrange記録()).Should().BeTrue();
    }

    /// <summary>未指定を指定した後に期間の終わりを加えてもプロジェクトに属する記録は検索に一致しません。</summary>
    [Fact]
    public void 未指定を指定した後に期間の終わりを加えてもプロジェクトに属する記録は検索に一致しません()
    {
        tested.BelongingTo(null).StartedBefore(期間の終わり).Matches(Arrange記録(project: 開発)).Should().BeFalse();
    }

    /// <summary>未指定を指定した後に期間の終わりを加えても所属のない記録は検索に一致します。</summary>
    [Fact]
    public void 未指定を指定した後に期間の終わりを加えても所属のない記録は検索に一致します()
    {
        tested.BelongingTo(null).StartedBefore(期間の終わり).Matches(Arrange記録()).Should().BeTrue();
    }

    /// <summary>検索条件に期間の始まりを加えても元の検索条件は絞り込まれません。</summary>
    [Fact]
    public void 検索条件に期間の始まりを加えても元の検索条件は絞り込まれません()
    {
        _ = tested.StartedFrom(期間の始まり);

        tested.Matches(Arrange記録(期間の始まり.AddTicks(-1))).Should().BeTrue();
    }

    /// <summary>検索条件に期間の終わりを加えても元の検索条件は絞り込まれません。</summary>
    [Fact]
    public void 検索条件に期間の終わりを加えても元の検索条件は絞り込まれません()
    {
        _ = tested.StartedBefore(期間の終わり);

        tested.Matches(Arrange記録(期間の終わり)).Should().BeTrue();
    }

    /// <summary>指定した時刻に開始し、30分後に終了した記録を用意します。</summary>
    /// <param name="startedAt">記録の開始時刻。省略時は期間内の時刻。</param>
    /// <param name="project">記録の所属先。省略時は所属なし。</param>
    /// <returns>検索条件と照合する終了済みの記録。</returns>
    static TimeRecord Arrange記録(DateTimeOffset? startedAt = null, Project? project = null)
    {
        var 開始時刻 = startedAt ?? 期間内の時刻;

        return new(Guid.NewGuid(), 開始時刻, 開始時刻.AddMinutes(30), project);
    }
}
