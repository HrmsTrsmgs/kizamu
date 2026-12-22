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

    /// <summary>記録を所有し、削除と復元を行う本人です。</summary>
    readonly User tested = new("user-a");
    /// <summary>本人とは別の利用者です。</summary>
    readonly User 別の利用者 = new("user-b");
    /// <summary>本人が登録した通常のプロジェクトです。</summary>
    readonly Project 開発;

    /// <summary>通常のプロジェクトを一件登録した本人を用意します。</summary>
    public UserRecordDeletionTests() => 開発 = tested.RegisterProject("開発");

    /// <summary>二件のうち一件を削除すると、もう一件だけが本人の一覧に残ることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 1] Userに本人の記録の削除を追加するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 本人が記録を削除すると本人の一覧からその記録だけがなくなります()
    {
        var 残す記録 = Arrange終了済みの記録();
        var 削除する記録 = Arrange終了済みの記録();

        tested.DeleteRecord(削除する記録);

        tested.TimeRecords().Should().Equal(残す記録);
    }

    /// <summary>終了していない記録も、終了させずに削除できることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 2] Userに本人の記録の削除を追加するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 進行中の記録を削除すると本人の一覧からなくなります()
    {
        var 進行中の記録 = tested.StartRecording(開始時刻, 開発);

        tested.DeleteRecord(進行中の記録);

        tested.TimeRecords().Should().BeEmpty();
    }

    /// <summary>他人の記録は削除できず、所有者の一覧が変わらないことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 3] 他人の記録の削除を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 別の利用者が記録の削除を要求すると拒否され所有者の一覧に記録が残ります()
    {
        var 本人の記録 = Arrange終了済みの記録();

        var 操作 = () => 別の利用者.DeleteRecord(本人の記録);

        操作.Should().ThrowExactly<RecordNotOwnedException>();
        tested.TimeRecords().Should().Equal(本人の記録);
    }

    /// <summary>終了済みの記録を元に戻すと、削除前と同じ識別子、時刻、所属を持つことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 4] Userに削除した記録の復元を追加するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 削除した記録を元に戻すと識別子と時刻と所属を保って本人の一覧に戻ります()
    {
        var 記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(記録);

        tested.RestoreRecord(記録);

        tested.TimeRecords().Should().Equal(new TimeRecord(記録.Id, 開始時刻, 終了時刻, 開発));
    }

    /// <summary>進行中に削除した記録は、終了時刻が付かずに戻ることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 5] Userに削除した記録の復元を追加するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 進行中に削除した記録を元に戻すと進行中のまま一覧に戻ります()
    {
        var 進行中の記録 = tested.StartRecording(開始時刻, 開発);
        tested.DeleteRecord(進行中の記録);

        tested.RestoreRecord(進行中の記録);

        tested.TimeRecords().Should().ContainSingle().Which.IsRecording.Should().BeTrue();
    }

    /// <summary>復元できるのは直近に削除した一件だけで、その前に削除した記録は戻らないことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 6] 復元の対象を直近の削除一件に限るときに、仮の入口を本物の操作へ置き換えて解除します。")]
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
    [Fact(Skip = "[記録の削除・利用者 7] 復元した記録を復元の対象から外すときに、仮の入口を本物の操作へ置き換えて解除します。")]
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
    [Fact(Skip = "[記録の削除・利用者 8] 他人が削除した記録の復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。")]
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
    [Fact(Skip = "[記録の削除・利用者 9] 同じ所属の記録と重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 同じプロジェクトの別の記録と時間が重なる場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.StartRecording(記録の途中の時刻, 開発);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>プロジェクト未指定も一つの所属として扱い、未指定同士の重なりを拒否することを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 10] プロジェクト未指定同士で重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void プロジェクト未指定の記録同士で時間が重なる場合は元に戻せません()
    {
        var 削除した記録 = Arrange終了済みの記録();
        tested.DeleteRecord(削除した記録);
        var 重なる記録 = tested.StartRecording(記録の途中の時刻);

        var 操作 = () => tested.RestoreRecord(削除した記録);

        操作.Should().ThrowExactly<RecordOverlapException>();
        tested.TimeRecords().Should().Equal(重なる記録);
    }

    /// <summary>所属が異なる記録とは時間が重なっても復元できることを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 11] 同じ所属の記録と重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 異なるプロジェクトの記録と時間が重なっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 調査の記録 = tested.StartRecording(記録の途中の時刻, tested.RegisterProject("調査"));

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 調査の記録]);
    }

    /// <summary>前の記録の終了と次の記録の開始が同じ時刻なら、重なりとみなさないことを確かめます。</summary>
    [Fact(Skip = "[記録の削除・利用者 12] 同じ所属の記録と重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。")]
    public void 終了時刻と同じ時刻に始まる同じプロジェクトの記録があっても元に戻せます()
    {
        var 削除した記録 = Arrange終了済みの記録(開発);
        tested.DeleteRecord(削除した記録);
        var 直後の記録 = tested.StartRecording(終了時刻, 開発);

        tested.RestoreRecord(削除した記録);

        tested.TimeRecords().Should().BeEquivalentTo([削除した記録, 直後の記録]);
    }

    /// <summary>開始時刻から終了時刻までの、本人の終了済みの記録を用意します。</summary>
    /// <param name="project">記録の所属先。省略時はプロジェクト未指定です。</param>
    /// <returns>本人の一覧にある終了済みの記録。</returns>
    TimeRecord Arrange終了済みの記録(Project? project = null) =>
        tested.EndRecording(tested.StartRecording(開始時刻, project), 終了時刻);
}

/// <summary>
/// 記録の削除と復元のテストが前提とする、利用者の公開操作の仮の入口です。
/// 本物の操作と例外がKizamu.Domainに入ったら、対応する宣言をここから取り除きます。
/// </summary>
/// <remarks>登録、開始、終了、一覧の操作と所有者の例外は、保存の作業で追加される公開操作と同じ形にしています。</remarks>
static class UserRecordDeletionProposals
{
    /// <summary>本人の記録を操作する仮の入口をまとめます。</summary>
    /// <param name="self">記録を所有する本人。</param>
    extension(User self)
    {
        /// <summary>プロジェクトを本人に登録します。</summary>
        /// <param name="name">登録するプロジェクトの名前。</param>
        /// <returns>識別子を持つ登録済みのプロジェクト。</returns>
        /// <exception cref="NotImplementedException">仮の入口のため常に送出します。</exception>
        public Project RegisterProject(string name) => throw new NotImplementedException();

        /// <summary>本人の作業記録を取得します。</summary>
        /// <returns>本人の作業記録の一覧。</returns>
        /// <exception cref="NotImplementedException">仮の入口のため常に送出します。</exception>
        public IReadOnlyList<TimeRecord> TimeRecords() => throw new NotImplementedException();

        /// <summary>本人の作業記録を開始します。</summary>
        /// <param name="at">開始時刻。</param>
        /// <param name="project">記録の所属先。省略時はプロジェクト未指定です。</param>
        /// <returns>開始した作業記録。</returns>
        /// <exception cref="NotImplementedException">仮の入口のため常に送出します。</exception>
        public TimeRecord StartRecording(DateTimeOffset at, Project? project = null) => throw new NotImplementedException();

        /// <summary>本人の作業記録を終了します。</summary>
        /// <param name="record">終了する本人の記録。</param>
        /// <param name="at">終了時刻。</param>
        /// <returns>終了した作業記録。</returns>
        /// <exception cref="NotImplementedException">仮の入口のため常に送出します。</exception>
        public TimeRecord EndRecording(TimeRecord record, DateTimeOffset at) => throw new NotImplementedException();

        /// <summary>本人の作業記録を削除し、直近に削除した一件として復元の対象にします。</summary>
        /// <param name="record">削除する本人の記録。進行中でも指定できます。</param>
        /// <exception cref="RecordNotOwnedException">記録が本人に属していない場合。</exception>
        /// <exception cref="NotImplementedException">仮の入口のため常に送出します。</exception>
        public void DeleteRecord(TimeRecord record) => throw new NotImplementedException();

        /// <summary>直近に削除した本人の記録を、削除前の内容のまま一覧に戻します。</summary>
        /// <param name="record">元に戻す記録。</param>
        /// <exception cref="RecordNotRestorableException">本人が直近に削除した記録ではない場合。</exception>
        /// <exception cref="RecordOverlapException">同じ所属の別の記録と時間が重なる場合。</exception>
        /// <exception cref="NotImplementedException">仮の入口のため常に送出します。</exception>
        public void RestoreRecord(TimeRecord record) => throw new NotImplementedException();
    }
}

/// <summary>利用者が所有しない作業記録を操作の対象に指定したことを示す、仮の失敗型です。</summary>
sealed class RecordNotOwnedException : Exception;

/// <summary>利用者が直近に削除した記録ではないため元に戻せないことを示す、仮の失敗型です。</summary>
sealed class RecordNotRestorableException : Exception;

/// <summary>同じ所属の別の記録と時間が重なることを示す、仮の失敗型です。</summary>
sealed class RecordOverlapException : Exception;
