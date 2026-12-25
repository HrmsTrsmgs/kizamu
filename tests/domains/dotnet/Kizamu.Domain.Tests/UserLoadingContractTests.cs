using AwesomeAssertions;
using Kizamu.Domain;

namespace Kizamu.Domain.Tests;

/// <summary>保存した内容から利用者を組み立てることと、直近に削除した記録を利用者から取得することを検証します。</summary>
public sealed class UserLoadingContractTests
{
    /// <summary>記録の開始時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>記録の終了時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = DateTimeOffset.Parse("2026-08-01T10:00:00Z");

    /// <summary>削除した記録を、削除を要求した側が控えていなくても利用者から取得できることを確かめます。</summary>
    [Fact(Skip = "[利用者の読み込み 1] 直近に削除した記録を取得する例に着手するときに、仮入口を User の公開プロパティへ置き換えて解除します。")]
    public void 記録を削除すると直近に削除した記録としてその記録を取得できます()
    {
        var tested = new User("user-a");
        var 記録 = tested.StartRecording(開始時刻);

        tested.DeleteRecord(記録);

        tested.LastDeletedRecord.Should().Be(記録);
    }

    /// <summary>元に戻した記録が、直近に削除した記録として残らないことを確かめます。</summary>
    [Fact(Skip = "[利用者の読み込み 2] 元に戻した記録を対象から外すことを守るテストとして解除します。先に1を解除します。")]
    public void 削除した記録を元に戻すと直近に削除した記録はなくなります()
    {
        var tested = new User("user-a");
        var 記録 = tested.StartRecording(開始時刻);
        tested.DeleteRecord(記録);

        tested.RestoreRecord(記録);

        tested.LastDeletedRecord.Should().BeNull();
    }

    /// <summary>組み立てに渡したプロジェクトと記録が、所属を保って本人の一覧に入ることを確かめます。</summary>
    [Fact(Skip = "[利用者の読み込み 3] 保存した内容から利用者を組み立てる例に着手するときに、仮入口を User のコンストラクターへ置き換えて解除します。")]
    public void 保存した内容から利用者を組み立てると本人のプロジェクトと記録が一覧に現れます()
    {
        var 開発 = new Project("開発", "development");
        var 記録 = new TimeRecord(Guid.NewGuid(), 開始時刻, 終了時刻, 開発);

        var tested = UserLoadingProposals.Load("user-a", [開発], [記録], lastDeletedRecord: null);

        tested.Projects.Should().Equal(開発);
        tested.TimeRecords().Should().Equal(記録);
    }

    /// <summary>組み立てた利用者から取得した直近に削除した記録を、そのまま元に戻せることを確かめます。</summary>
    [Fact(Skip = "[利用者の読み込み 4] 直近に削除した記録も含めて組み立てる例に着手するときに、仮入口を User のコンストラクターへ置き換えて解除します。先に1と3を解除します。")]
    public void 保存した内容から組み立てた利用者でも直近に削除した記録を元に戻せます()
    {
        var 削除した記録 = new TimeRecord(Guid.NewGuid(), 開始時刻, 終了時刻);
        var tested = UserLoadingProposals.Load("user-a", [], [], 削除した記録);
        var 取得した記録 = tested.LastDeletedRecord;
        取得した記録.Should().NotBeNull();

        tested.RestoreRecord(取得した記録);

        tested.TimeRecords().Should().Equal(削除した記録);
    }
}

/// <summary>未実装の、利用者の組み立てと直近に削除した記録の取得の仮入口です。公開APIの提案であり実装ではありません。</summary>
static class UserLoadingProposals
{
    /// <summary>保存した内容から利用者を組み立てる、User のコンストラクターの仮入口です。</summary>
    /// <param name="id">利用者の識別子。</param>
    /// <param name="projects">本人が登録したプロジェクト。</param>
    /// <param name="records">本人の一覧にある作業記録。</param>
    /// <param name="lastDeletedRecord">本人が直近に削除した作業記録。ない場合は null。</param>
    /// <returns>保存した内容を持つ利用者。</returns>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static User Load(string id, IReadOnlyList<Project> projects, IReadOnlyList<TimeRecord> records, TimeRecord? lastDeletedRecord) => throw new NotImplementedException();

    /// <summary>利用者に追加する公開プロパティの仮入口です。</summary>
    /// <param name="self">直近に削除した記録を調べる利用者。</param>
    extension(User self)
    {
        /// <summary>本人が直近に削除した作業記録を取得する仮入口です。ない場合は null とします。</summary>
        /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
        public TimeRecord? LastDeletedRecord => throw new NotImplementedException();
    }
}
