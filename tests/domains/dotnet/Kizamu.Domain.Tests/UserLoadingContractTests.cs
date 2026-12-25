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
    [Fact]
    public void 記録を削除すると直近に削除した記録としてその記録を取得できます()
    {
        var tested = new User("user-a");
        var 記録 = tested.StartRecording(開始時刻);

        tested.DeleteRecord(記録);

        tested.LastDeletedRecord.Should().Be(記録);
    }

    /// <summary>元に戻した記録が、直近に削除した記録として残らないことを確かめます。</summary>
    [Fact]
    public void 削除した記録を元に戻すと直近に削除した記録はなくなります()
    {
        var tested = new User("user-a");
        var 記録 = tested.StartRecording(開始時刻);
        tested.DeleteRecord(記録);

        tested.RestoreRecord(記録);

        tested.LastDeletedRecord.Should().BeNull();
    }

    /// <summary>組み立てに渡したプロジェクトと記録が、所属を保って本人の一覧に入ることを確かめます。</summary>
    [Fact]
    public void 保存した内容から利用者を組み立てると本人のプロジェクトと記録が一覧に現れます()
    {
        var 開発 = new Project("開発", "development");
        var 記録 = new TimeRecord(Guid.NewGuid(), 開始時刻, 終了時刻, 開発);

        var tested = new User("user-a", [開発], [記録], lastDeletedRecord: null);

        tested.Projects.Should().Equal(開発);
        tested.TimeRecords().Should().Equal(記録);
    }

    /// <summary>組み立てに渡した直近に削除した記録を、利用者から取得できることを確かめます。</summary>
    [Fact]
    public void 保存した内容から利用者を組み立てると直近に削除した記録を取得できます()
    {
        var 削除した記録 = new TimeRecord(Guid.NewGuid(), 開始時刻, 終了時刻);

        var tested = new User("user-a", [], [], 削除した記録);

        tested.LastDeletedRecord.Should().Be(削除した記録);
    }
}
