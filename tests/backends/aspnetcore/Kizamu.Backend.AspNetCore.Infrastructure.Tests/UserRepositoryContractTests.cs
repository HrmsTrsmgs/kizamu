using AwesomeAssertions;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests;

/// <summary>利用者単位の保存と別セッションからの復元を検証します。</summary>
public sealed class UserRepositoryContractTests
{
    /// <summary>記録の開始時刻です。</summary>
    static readonly DateTimeOffset StartedAt = DateTimeOffset.Parse("2026-01-01T09:00:00Z");
    /// <summary>記録の終了時刻です。</summary>
    static readonly DateTimeOffset EndedAt = DateTimeOffset.Parse("2026-01-01T10:00:00Z");

    /// <summary>未保存の利用者を復元すると本人の状態は空です</summary>
    [Fact(Skip = "[利用者保存 1] この例の Red 着手時に仮入口を対象の保存・復元操作へ置き換えて解除します。")]
    public async Task 未保存の利用者を復元すると本人の状態は空です()
    {
        var fixture = CreateFixture();
        var user = await fixture.OpenSession().GetAsync("user-a");
        Assert.Empty(user.Projects);
        Assert.Empty(user.TimeRecords);
    }

    /// <summary>複数の変更を一度保存するとプロジェクトと記録の所属が復元されます</summary>
    [Fact(Skip = "[利用者保存 2] この例の Red 着手時に仮入口を対象の保存・復元操作へ置き換えて解除します。")]
    public async Task 複数の変更を一度保存するとプロジェクトと記録の所属が復元されます()
    {
        var fixture = CreateFixture();
        var session = fixture.OpenSession();
        var user = await session.GetAsync("user-a");
        var project = user.RegisterProject("開発");
        user.RegisterProject("調査");
        var record = user.StartRecording(StartedAt, project);
        user.EndRecording(record, EndedAt);
        Assert.True(await session.SaveAsync(user));
        var restored = await fixture.OpenSession().GetAsync("user-a");
        Assert.Equal(2, restored.Projects.Count);
        var restoredProject = Assert.Single(restored.Projects, item => item.Name == "開発");
        var restoredRecord = Assert.Single(restored.TimeRecords);
        Assert.NotNull(project.Id);
        Assert.Equal(project.Id, restoredProject.Id);
        Assert.Equal(restoredProject.Id, restoredRecord.Project?.Id);
        Assert.Equal(StartedAt, restoredRecord.StartedAt);
        Assert.Equal(EndedAt, restoredRecord.EndedAt);
    }

    /// <summary>本人の変更を保存しても他の利用者のプロジェクトと記録は変わりません</summary>
    [Fact(Skip = "[利用者保存 3] この例の Red 着手時に仮入口を対象の保存・復元操作へ置き換えて解除します。")]
    public async Task 本人の変更を保存しても他の利用者のプロジェクトと記録は変わりません()
    {
        var fixture = CreateFixture();
        var otherSession = fixture.OpenSession();
        var other = await otherSession.GetAsync("user-b");
        var otherProject = other.RegisterProject("他人");
        var otherRecord = other.StartRecording(StartedAt, otherProject);
        Assert.NotNull(otherProject.Id);
        Assert.True(await otherSession.SaveAsync(other));
        var session = fixture.OpenSession();
        var user = await session.GetAsync("user-a");
        var project = user.RegisterProject("本人");
        var record = user.StartRecording(StartedAt, project);
        Assert.NotNull(project.Id);
        Assert.True(await session.SaveAsync(user));
        var restoredOther = await fixture.OpenSession().GetAsync("user-b");
        Assert.Equal(otherProject.Id, Assert.Single(restoredOther.Projects).Id);
        var restoredRecord = Assert.Single(restoredOther.TimeRecords);
        Assert.Equal(otherRecord.Id, restoredRecord.Id);
        Assert.Equal(otherProject.Id, restoredRecord.Project?.Id);
        Assert.True(restoredRecord.IsRecording);
        var restoredUser = await fixture.OpenSession().GetAsync("user-a");
        Assert.Equal(project.Id, Assert.Single(restoredUser.Projects).Id);
        var restoredUserRecord = Assert.Single(restoredUser.TimeRecords);
        Assert.Equal(record.Id, restoredUserRecord.Id);
        Assert.Equal(project.Id, restoredUserRecord.Project?.Id);
        Assert.True(restoredUserRecord.IsRecording);
    }

    /// <summary>復元した利用者の未保存の変更は別セッションの復元結果に現れません</summary>
    [Fact(Skip = "[利用者保存 4] この例の Red 着手時に仮入口を対象の保存・復元操作へ置き換えて解除します。")]
    public async Task 復元した利用者の未保存の変更は別セッションの復元結果に現れません()
    {
        var fixture = CreateFixture();
        var user = await fixture.OpenSession().GetAsync("user-a");
        user.RegisterProject("未保存");
        Assert.Empty((await fixture.OpenSession().GetAsync("user-a")).Projects);
    }

    /// <summary>保存失敗の変更は別セッションの復元結果に現れません</summary>
    [Fact(Skip = "[利用者保存 5] この例の Red 着手時に仮入口を対象の保存・復元操作へ置き換えて解除します。")]
    public async Task 保存失敗の変更は別セッションの復元結果に現れません()
    {
        var fixture = CreateFixture();
        var session = fixture.OpenSession();
        var user = await session.GetAsync("user-a");
        user.RegisterProject("保存済み");
        Assert.True(await session.SaveAsync(user));
        user.RegisterProject("保存失敗");
        fixture.RejectNextSave();
        await Assert.ThrowsAsync<SaveRejectedException>(async () => { await session.SaveAsync(user); });
        Assert.Equal("保存済み", Assert.Single((await fixture.OpenSession().GetAsync("user-a")).Projects).Name);
    }

    /// <summary>同じ状態から同一プロジェクトを開始すると後の保存は競合となり最初の記録を保持します</summary>
    [Fact(Skip = "[利用者保存 6] この例の Red 着手時に仮入口を対象の保存・復元操作へ置き換えて解除します。")]
    public async Task 同じ状態から同一プロジェクトを開始すると後の保存は競合となり最初の記録を保持します()
    {
        var fixture = CreateFixture();
        var seedSession = fixture.OpenSession();
        var seed = await seedSession.GetAsync("user-a");
        seed.RegisterProject("開発");
        Assert.True(await seedSession.SaveAsync(seed));
        var firstSession = fixture.OpenSession();
        var secondSession = fixture.OpenSession();
        var first = await firstSession.GetAsync("user-a");
        var second = await secondSession.GetAsync("user-a");
        var firstProject = Assert.Single(first.Projects);
        var firstRecord = first.StartRecording(StartedAt, firstProject);
        Assert.NotNull(firstProject.Id);
        second.StartRecording(StartedAt, Assert.Single(second.Projects));
        Assert.True(await firstSession.SaveAsync(first));
        Assert.False(await secondSession.SaveAsync(second));
        var restoredRecord = Assert.Single((await fixture.OpenSession().GetAsync("user-a")).TimeRecords);
        Assert.Equal(firstRecord.Id, restoredRecord.Id);
        Assert.Equal(firstProject.Id, restoredRecord.Project?.Id);
        Assert.True(restoredRecord.IsRecording);
    }

    /// <summary>同じ状態から異なる変更を保存すると後の変更が先の変更を消しません</summary>
    [Fact(Skip = "[利用者保存 7] 戻り値を使うのは仮の例です。この例の Red 着手時に対象の操作と競合結果へ置き換えて解除します。")]
    public async Task 同じ状態から異なる変更を保存すると後の変更が先の変更を消しません()
    {
        var fixture = CreateFixture();
        var firstSession = fixture.OpenSession();
        var secondSession = fixture.OpenSession();
        var first = await firstSession.GetAsync("user-a");
        var second = await secondSession.GetAsync("user-a");
        first.RegisterProject("開発");
        second.RegisterProject("調査");
        Assert.True(await firstSession.SaveAsync(first));
        if (!await secondSession.SaveAsync(second))
        {
            var retrySession = fixture.OpenSession();
            var retry = await retrySession.GetAsync("user-a");
            retry.RegisterProject("調査");
            Assert.True(await retrySession.SaveAsync(retry));
        }
        var restored = await fixture.OpenSession().GetAsync("user-a");
        restored.Projects.Select(project => project.Name).Should().BeEquivalentTo(["開発", "調査"]);
    }

    /// <summary>削除した記録を保存すると別のセッションで取り出した本人でも元に戻せます</summary>
    [Fact(Skip = "[利用者保存 8] この例の Red 着手時に仮入口を対象の保存・復元操作へ置き換えて解除します。先に[利用者の読み込み 4]を解除します。")]
    public async Task 削除した記録を保存すると別のセッションで取り出した本人でも元に戻せます()
    {
        var fixture = CreateFixture();
        var session = fixture.OpenSession();
        var user = await session.GetAsync("user-a");
        var record = user.StartRecording(StartedAt, user.RegisterProject("開発"));
        user.DeleteRecord(record);
        Assert.True(await session.SaveAsync(user));
        var loaded = await fixture.OpenSession().GetAsync("user-a");
        Assert.NotNull(loaded.LastDeletedRecord);
        loaded.RestoreRecord(loaded.LastDeletedRecord);
        loaded.TimeRecords.Should().Equal(record);
    }

    /// <summary>共有ストアと独立したセッションを用意するテスト用仮入口です。</summary>
    /// <returns>共有ストアを用意するテスト用の仮の準備。</returns>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    static IUserStoreFixture CreateFixture() => throw new NotImplementedException();
}

/// <summary>共有ストアと失敗注入のテスト準備を表します。</summary>
interface IUserStoreFixture
{
    /// <summary>共有ストアに接続する独立したセッションを作成します。</summary>
    /// <returns>独立した読み書きを行う仮の保存先。</returns>
    IUserRepositoryProposal OpenSession();
    /// <summary>次の保存を失敗させるテスト準備です。処理途中の失敗や原子性はこの入口では指定しません。</summary>
    void RejectNextSave();
}
/// <summary>利用者単位の保存先の仮提案です。</summary>
interface IUserRepositoryProposal
{
    /// <summary>指定された本人の状態を復元します。完了時に復元が終わっています。</summary>
    /// <param name="id">復元する本人の識別子。</param>
    /// <returns>本人の復元状態。未保存なら空の状態。</returns>
    Task<IUserStateProposal> GetAsync(string id);
    /// <summary>本人の状態を保存します。完了時に保存または競合判定が終わっています。</summary>
    /// <param name="user">保存する本人の状態。</param>
    /// <returns>保存成功なら true、競合なら false とする未決の仮の結果。</returns>
    /// <exception cref="SaveRejectedException">テスト準備で保存失敗を指定した場合の仮の例外。</exception>
    Task<bool> SaveAsync(IUserStateProposal user);
}
/// <summary>保存対象の利用者操作の仮提案です。</summary>
interface IUserStateProposal
{
    /// <summary>本人のプロジェクトです。</summary>
    IReadOnlyList<Project> Projects { get; }
    /// <summary>本人の記録です。</summary>
    IReadOnlyList<TimeRecord> TimeRecords { get; }
    /// <summary>本人が直近に削除した記録です。ない場合は null です。</summary>
    TimeRecord? LastDeletedRecord { get; }
    /// <summary>本人のプロジェクトを登録します。</summary>
    /// <param name="name">登録する名前。</param>
    /// <returns>登録したプロジェクトの仮の戻り値。</returns>
    Project RegisterProject(string name);
    /// <summary>本人のプロジェクトで記録を開始します。</summary>
    /// <param name="at">開始時刻。</param>
    /// <param name="project">本人の所属先。</param>
    /// <returns>開始した記録の仮の戻り値。</returns>
    TimeRecord StartRecording(DateTimeOffset at, Project project);
    /// <summary>本人の記録を終了します。</summary>
    /// <param name="record">終了する本人の記録。</param>
    /// <param name="at">終了時刻。</param>
    /// <returns>終了した記録の仮の戻り値。</returns>
    TimeRecord EndRecording(TimeRecord record, DateTimeOffset at);
    /// <summary>本人の記録を一覧から削除し、直近に削除した記録として保持します。</summary>
    /// <param name="record">削除する本人の記録。</param>
    void DeleteRecord(TimeRecord record);
    /// <summary>直近に削除した記録を本人の一覧に戻します。</summary>
    /// <param name="record">元に戻す、直近に削除した本人の記録。</param>
    void RestoreRecord(TimeRecord record);
}
/// <summary>保存失敗を表す仮の例外です。</summary>
sealed class SaveRejectedException : Exception;
