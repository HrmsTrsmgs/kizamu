using AwesomeAssertions;
using Kizamu.Domain;

namespace Kizamu.Domain.Tests;

/// <summary>利用者が本人の作業記録を削除し、直近に削除した一件を元に戻す操作を検証します。</summary>
public sealed class UserRecordDeletionTests
{
    /// <summary>削除の対象になる記録の開始時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>削除の対象になる記録の終了時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = new(2026, 8, 1, 10, 0, 0, TimeSpan.Zero);
    /// <summary>削除の対象になる記録の開始と終了の間にある時刻です。</summary>
    static readonly DateTimeOffset 記録の途中の時刻 = new(2026, 8, 1, 9, 30, 0, TimeSpan.Zero);
    /// <summary>削除の対象になる記録より前に始まる記録の開始時刻です。</summary>
    static readonly DateTimeOffset 直前の記録の開始時刻 = new(2026, 8, 1, 8, 0, 0, TimeSpan.Zero);
    /// <summary>削除の対象になる記録の時間内に収まる記録の開始時刻です。</summary>
    static readonly DateTimeOffset 時間内の記録の開始時刻 = new(2026, 8, 1, 9, 15, 0, TimeSpan.Zero);
    /// <summary>削除の対象になる記録の時間内に収まる記録の終了時刻です。</summary>
    static readonly DateTimeOffset 時間内の記録の終了時刻 = new(2026, 8, 1, 9, 45, 0, TimeSpan.Zero);
    /// <summary>削除の対象になる記録より後に終わる記録の終了時刻です。</summary>
    static readonly DateTimeOffset 後の記録の終了時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);

    /// <summary>記録を所有し、削除と復元を行う本人です。</summary>
    readonly User tested = new("user-a");
    /// <summary>本人とは別の利用者です。</summary>
    readonly User 別の利用者 = new("user-b");
    /// <summary>本人が登録した通常のプロジェクトです。</summary>
    readonly Project 開発;

    /// <summary>通常のプロジェクトを一件登録した本人を用意します。</summary>
    public UserRecordDeletionTests() => 開発 = tested.RegisterProject("開発");

    /// <summary>二件のうち一件を削除すると、もう一件だけが本人の一覧に残ることを確かめます。</summary>
    [Fact]
    public void 本人が記録を削除すると本人の一覧からその記録だけがなくなります()
    {
        var 残す記録 = Arrange終了済みの記録();
        var 削除する記録 = Arrange終了済みの記録();

        tested.DeleteRecord(削除する記録);

        tested.TimeRecords().Should().Equal(残す記録);
    }

    /// <summary>終了していない記録も、終了させずに削除できることを確かめます。</summary>
    [Fact]
    public void 進行中の記録を削除すると本人の一覧からなくなります()
    {
        var 進行中の記録 = tested.StartRecording(開始時刻, 開発);

        tested.DeleteRecord(進行中の記録);

        tested.TimeRecords().Should().BeEmpty();
    }

    /// <summary>他人の記録は削除できず、所有者の一覧が変わらないことを確かめます。</summary>
    [Fact]
    public void 別の利用者が記録の削除を要求すると拒否され所有者の一覧に記録が残ります()
    {
        var 本人の記録 = Arrange終了済みの記録();

        var 操作 = () => 別の利用者.DeleteRecord(本人の記録);

        操作.Should().ThrowExactly<RecordNotOwnedException>();
        tested.TimeRecords().Should().Equal(本人の記録);
    }

    /// <summary>終了済みの記録を元に戻すと、削除前と同じ識別子、時刻、所属を持つことを確かめます。</summary>
    [Fact]
    public void 削除した記録を元に戻すと識別子と時刻と所属を保って本人の一覧に戻ります()
    {
        var 記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(記録);

        tested.RestoreRecord(記録);

        tested.TimeRecords().Should().Equal(new TimeRecord(記録.Id, 開始時刻, 終了時刻, 開発));
    }

    /// <summary>進行中に削除した記録は、終了時刻が付かずに戻ることを確かめます。</summary>
    [Fact]
    public void 進行中に削除した記録を元に戻すと進行中のまま一覧に戻ります()
    {
        var 進行中の記録 = tested.StartRecording(開始時刻, 開発);
        tested.DeleteRecord(進行中の記録);

        tested.RestoreRecord(進行中の記録);

        tested.TimeRecords().Should().ContainSingle().Which.IsRecording.Should().BeTrue();
    }

    /// <summary>復元できるのは直近に削除した一件だけで、その前に削除した記録は戻らないことを確かめます。</summary>
    [Fact]
    public void 別の記録を削除した後は前に削除した記録を元に戻せません()
    {
        var 先に削除した記録 = Arrange終了済みの記録();
        var 直近に削除した記録 = Arrange終了済みの記録();
        tested.DeleteRecord(先に削除した記録);
        tested.DeleteRecord(直近に削除した記録);

        var 操作 = () => tested.RestoreRecord(先に削除した記録);

        操作.Should().ThrowExactly<RecordNotRestorableException>();
        tested.TimeRecords().Should().BeEmpty();
    }

    /// <summary>元に戻した記録は復元の対象から外れ、一覧に重複しないことを確かめます。</summary>
    [Fact]
    public void 一度元に戻した記録をもう一度戻すことはできず一覧の記録は一件のままです()
    {
        var 記録 = Arrange終了済みの記録();
        tested.DeleteRecord(記録);
        tested.RestoreRecord(記録);

        var 操作 = () => tested.RestoreRecord(記録);

        操作.Should().ThrowExactly<RecordNotRestorableException>();
        tested.TimeRecords().Should().Equal(記録);
    }

    /// <summary>本人が削除した記録を他人は戻せず、どちらの一覧にも現れないことを確かめます。</summary>
    [Fact]
    public void 別の利用者は本人が削除した記録を元に戻せません()
    {
        var 記録 = Arrange終了済みの記録();
        tested.DeleteRecord(記録);

        var 操作 = () => 別の利用者.RestoreRecord(記録);

        操作.Should().ThrowExactly<RecordNotRestorableException>();
        tested.TimeRecords().Should().BeEmpty();
        別の利用者.TimeRecords().Should().BeEmpty();
    }

    /// <summary>削除後に同じプロジェクトで始めた記録と時間が重なる場合、元の記録を戻せないことを確かめます。</summary>
    [Fact]
    public void 同じプロジェクトの別の記録と時間が重なる場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.StartRecording(記録の途中の時刻, 開発);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>記録中に削除した記録も、削除後に同じプロジェクトで始めた記録と時間が重なる場合は戻せないことを確かめます。</summary>
    [Fact]
    public void 記録中に削除した記録は同じプロジェクトで後から始めた記録があると元に戻せません()
    {
        var 削除した記録 = tested.StartRecording(開始時刻, 開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.StartRecording(記録の途中の時刻, 開発);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>プロジェクト未指定の記録は同時に複数を記録できるため、未指定同士で時間が重なっても復元できることを確かめます。</summary>
    [Fact]
    public void プロジェクト未指定の記録同士は時間が重なっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録();
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.StartRecording(記録の途中の時刻);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 重なる記録]);
    }

    /// <summary>所属が異なる記録とは時間が重なっても復元できることを確かめます。</summary>
    [Fact]
    public void 異なるプロジェクトの記録と時間が重なっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 調査の記録 = tested.StartRecording(記録の途中の時刻, tested.RegisterProject("調査"));

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 調査の記録]);
    }

    /// <summary>前の記録の終了と次の記録の開始が同じ時刻なら、重なりとみなさないことを確かめます。</summary>
    [Fact]
    public void 終了時刻と同じ時刻に始まる同じプロジェクトの記録があっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 直後の記録 = tested.StartRecording(終了時刻, 開発);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 直後の記録]);
    }

    /// <summary>前の記録の終了が削除した記録の開始と同じ時刻なら、重なりとみなさないことを確かめます。</summary>
    [Fact]
    public void 削除した記録の開始時刻に終わった同じプロジェクトの記録があっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 直前の記録 = tested.EndRecording(tested.StartRecording(直前の記録の開始時刻, 開発), 開始時刻);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 直前の記録]);
    }

    /// <summary>削除した記録の時間内に始まって終わった記録も、同じプロジェクトなら重なりとして復元を拒否することを確かめます。</summary>
    [Fact]
    public void 削除した記録の時間内に終わった同じプロジェクトの記録がある場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.EndRecording(tested.StartRecording(時間内の記録の開始時刻, 開発), 時間内の記録の終了時刻);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>本人の一覧にない記録の削除を拒否しても、直近に削除した記録が復元の対象のままであることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加1] 削除の拒否で復元の対象が変わらないことを守るテストとして解除します。")]
    public void 別の利用者の記録の削除を拒否された後も直近に削除した記録を元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録();
        tested.DeleteRecord(削除した記録);
        var 別の利用者の記録 = 別の利用者.StartRecording(開始時刻);
        var 拒否される操作 = () => tested.DeleteRecord(別の利用者の記録);
        拒否される操作.Should().ThrowExactly<RecordNotOwnedException>();

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().Equal(削除した記録);
    }

    /// <summary>直近でない記録の復元を拒否しても、直近に削除した記録が復元の対象のままであることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加2] 対象違いの復元の拒否で復元の対象が変わらないことを守るテストとして解除します。")]
    public void 直近でない記録の復元を拒否された後も直近に削除した記録を元に戻せます()
    {
        var 先に削除した記録 = Arrange終了済みの記録();
        var 直近に削除した記録 = Arrange終了済みの記録();
        tested.DeleteRecord(先に削除した記録);
        tested.DeleteRecord(直近に削除した記録);
        var 拒否される操作 = () => tested.RestoreRecord(先に削除した記録);
        拒否される操作.Should().ThrowExactly<RecordNotRestorableException>();

        tested.RestoreRecord(直近に削除した記録);

        tested.TimeRecords().Should().Equal(直近に削除した記録);
    }

    /// <summary>次の削除で破棄した前の一件が、直近の一件を元に戻した後に復元の対象へ戻らないことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加3] 前に削除した記録を破棄し続けることを守るテストとして解除します。")]
    public void 直近に削除した記録を元に戻した後も前に削除した記録は元に戻せません()
    {
        var 先に削除した記録 = Arrange終了済みの記録();
        var 直近に削除した記録 = Arrange終了済みの記録();
        tested.DeleteRecord(先に削除した記録);
        tested.DeleteRecord(直近に削除した記録);
        tested.RestoreRecord(直近に削除した記録);

        var 操作 = () => tested.RestoreRecord(先に削除した記録);

        操作.Should().ThrowExactly<RecordNotRestorableException>();
        tested.TimeRecords().Should().Equal(直近に削除した記録);
    }

    /// <summary>一度復元した記録も、削除し直せば直近に削除した一件として復元できることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加4] 復元した記録を削除し直せることを守るテストとして解除します。")]
    public void 元に戻した記録をもう一度削除すると再び元に戻せます()
    {
        var 記録 = Arrange終了済みの記録();
        tested.DeleteRecord(記録);
        tested.RestoreRecord(記録);
        tested.DeleteRecord(記録);

        tested.RestoreRecord(記録);

        tested.TimeRecords().Should().Equal(記録);
    }

    /// <summary>復元の対象でない記録は、一覧の自分自身と時間が重なっていても、復元の対象でないことを理由に拒否することを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加5] 復元の対象の確認を重なりの判定より先に行うことを守るテストとして解除します。")]
    public void 元に戻したプロジェクトの記録をもう一度戻そうとすると重なりではなく対象外として拒否されます()
    {
        var 記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(記録);
        tested.RestoreRecord(記録);

        var 操作 = () => tested.RestoreRecord(記録);

        操作.Should().ThrowExactly<RecordNotRestorableException>();
        tested.TimeRecords().Should().Equal(記録);
    }

    /// <summary>削除の前からあった重なりも、復元を拒否する理由になることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加6] 削除前からある重なりの拒否を守るテストとして解除します。")]
    public void 削除する前から同じプロジェクトの記録と重なっていた記録は元に戻せません()
    {
        var 削除する記録 = Arrange終了済みの記録(開発);
        var 重なる記録 = tested.StartRecording(記録の途中の時刻, 開発);
        tested.DeleteRecord(削除する記録);

        var 操作 = () => tested.RestoreRecord(削除する記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>削除した記録より前に始まり、その時間内に終わった記録とも重なりになることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加7] 開始をまたぐ記録との重なりを守るテストとして解除します。")]
    public void 削除した記録の開始をまたぐ同じプロジェクトの終了済みの記録がある場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.EndRecording(tested.StartRecording(直前の記録の開始時刻, 開発), 記録の途中の時刻);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>削除した記録の時間内に始まり、その後に終わった記録とも重なりになることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加8] 終了をまたぐ記録との重なりを守るテストとして解除します。")]
    public void 削除した記録の終了をまたぐ同じプロジェクトの終了済みの記録がある場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.EndRecording(tested.StartRecording(記録の途中の時刻, 開発), 後の記録の終了時刻);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>削除した記録より前に始まって後に終わった記録とも重なりになることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加9] 時間全体を含む記録との重なりを守るテストとして解除します。")]
    public void 削除した記録の時間全体を含む同じプロジェクトの終了済みの記録がある場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.EndRecording(tested.StartRecording(直前の記録の開始時刻, 開発), 後の記録の終了時刻);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>記録中の記録は以後も続くため、削除した記録より前に始まっていても重なりになることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加10] 前に始まった記録中の記録との重なりを守るテストとして解除します。")]
    public void 削除した記録より前に始まった同じプロジェクトの記録中の記録がある場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.StartRecording(直前の記録の開始時刻, 開発);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>同じプロジェクトの記録が複数ある場合は、そのすべてを重なりの対象にすることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加11] 複数の記録を重なりの対象にすることを守るテストとして解除します。")]
    public void 同じプロジェクトに重ならない記録があっても重なる記録が一件あれば元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 直前の記録 = tested.EndRecording(tested.StartRecording(直前の記録の開始時刻, 開発), 開始時刻);
        var 重なる記録 = tested.EndRecording(tested.StartRecording(時間内の記録の開始時刻, 開発), 時間内の記録の終了時刻);
        var 直後の記録 = tested.StartRecording(終了時刻, 開発);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().BeEquivalentTo([直前の記録, 重なる記録, 直後の記録]);
    }

    /// <summary>重なりで復元を拒否しても削除した記録を復元の対象に残し、重なりがなくなれば戻せることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加12] 重なりの拒否で復元の対象が変わらないことを守るテストとして解除します。")]
    public void 重なりで復元を拒否された記録は重なる記録を削除した記録の開始時刻で終了すると元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.StartRecording(直前の記録の開始時刻, 開発);
        var 拒否される操作 = () => tested.RestoreRecord(削除した記録);
        拒否される操作.Should().ThrowExactly<RecordOverlapException>();
        var 終了した記録 = tested.EndRecording(重なる記録, 開始時刻);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 終了した記録]);
    }

    /// <summary>記録中に削除した記録は以後も続くため、開始より後の終了済みの記録と重なりになることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加13] 記録中に削除した記録と終了済みの記録の重なりを守るテストとして解除します。")]
    public void 記録中に削除した記録は開始より後に終わった同じプロジェクトの記録があると元に戻せません()
    {
        var 削除した記録 = tested.StartRecording(開始時刻, 開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.EndRecording(tested.StartRecording(時間内の記録の開始時刻, 開発), 時間内の記録の終了時刻);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>記録中に削除した記録でも、開始と同じ時刻に終わった記録とは重ならないことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加14] 記録中に削除した記録の開始時刻の境界を守るテストとして解除します。")]
    public void 記録中に削除した記録は開始時刻に終わった同じプロジェクトの記録があっても元に戻せます()
    {
        var 削除した記録 = tested.StartRecording(開始時刻, 開発);
        tested.DeleteRecord(削除した記録);
        var 直前の記録 = tested.EndRecording(tested.StartRecording(直前の記録の開始時刻, 開発), 開始時刻);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 直前の記録]);
    }

    /// <summary>所属のある記録を戻すときは、未指定の記録との重なりを拒否の理由にしないことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加15] 一覧側だけが未指定の重なりを許すことを守るテストとして解除します。")]
    public void プロジェクトの記録はプロジェクト未指定の記録と時間が重なっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 未指定の記録 = tested.StartRecording(記録の途中の時刻);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 未指定の記録]);
    }

    /// <summary>未指定の記録を戻すときは、所属のある記録との重なりを拒否の理由にしないことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 追加16] 戻す側だけが未指定の重なりを許すことを守るテストとして解除します。")]
    public void プロジェクト未指定の記録はプロジェクトの記録と時間が重なっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録();
        tested.DeleteRecord(削除した記録);
        var 開発の記録 = tested.StartRecording(記録の途中の時刻, 開発);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 開発の記録]);
    }

    /// <summary>開始時刻から終了時刻までの、本人の終了済みの記録を用意します。</summary>
    /// <param name="project">記録の所属先。省略時はプロジェクト未指定です。</param>
    /// <returns>本人の一覧にある終了済みの記録。</returns>
    TimeRecord Arrange終了済みの記録(Project? project = null) =>
        tested.EndRecording(tested.StartRecording(開始時刻, project), 終了時刻);
}
