using Kizamu.Domain;

namespace Kizamu.Domain.Tests;

/// <summary>利用者が所有するプロジェクトと記録の操作を検証します。</summary>
public sealed class UserOwnershipContractTests
{
    /// <summary>開始時刻です。</summary>
    static readonly DateTimeOffset StartedAt = DateTimeOffset.Parse("2026-01-01T09:00:00Z");
    /// <summary>終了時刻です。</summary>
    static readonly DateTimeOffset EndedAt = DateTimeOffset.Parse("2026-01-01T10:00:00Z");

    /// <summary>本人がプロジェクトを登録すると本人の一覧に追加されます</summary>
    [Fact(Skip = "[利用者所有 1] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 本人がプロジェクトを登録すると本人の一覧に追加されます()
    {
        var user = new User("user-a");
        var project = user.RegisterProject("開発");
        Assert.NotNull(project.Id);
        Assert.Contains(user.Projects(), item => item.Id == project.Id && item.Name == "開発");
    }

    /// <summary>本人のプロジェクトで開始して終了すると所属と開始終了時刻が保持されます</summary>
    [Fact(Skip = "[利用者所有 2] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 本人のプロジェクトで開始して終了すると所属と開始終了時刻が保持されます()
    {
        var user = new User("user-a");
        var project = user.RegisterProject("開発");
        var started = user.StartRecording(StartedAt, project);
        user.EndRecording(started, EndedAt);
        var record = Assert.Single(user.TimeRecords());
        Assert.NotNull(project.Id);
        Assert.Equal(project.Id, record.Project?.Id);
        Assert.Equal(StartedAt, record.StartedAt);
        Assert.Equal(EndedAt, record.EndedAt);
    }

    /// <summary>他の利用者のプロジェクトでは記録を開始できません</summary>
    [Fact(Skip = "[利用者所有 3] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 他の利用者のプロジェクトでは記録を開始できません()
    {
        var user = new User("user-a");
        var other = new User("user-b");
        var project = other.RegisterProject("他人");
        Assert.Throws<ProjectNotOwnedException>(() => user.StartRecording(StartedAt, project));
        Assert.Empty(user.TimeRecords());
    }

    /// <summary>他の利用者の記録は終了できません</summary>
    [Fact(Skip = "[利用者所有 4] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 他の利用者の記録は終了できません()
    {
        var user = new User("user-a");
        var other = new User("user-b");
        var record = other.StartRecording(StartedAt);
        Assert.Throws<RecordNotOwnedException>(() => user.EndRecording(record, EndedAt));
        Assert.Null(Assert.Single(other.TimeRecords()).EndedAt);
    }

    /// <summary>同じプロジェクトの記録を二重に開始できません</summary>
    [Fact(Skip = "[利用者所有 5] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 同じプロジェクトの記録を二重に開始できません()
    {
        var user = new User("user-a");
        var project = user.RegisterProject("開発");
        user.StartRecording(StartedAt, project);
        Assert.Throws<AlreadyRecordingException>(() => user.StartRecording(StartedAt, project));
        Assert.Single(user.TimeRecords());
    }

    /// <summary>異なるプロジェクトの記録は同時に開始できます</summary>
    [Fact(Skip = "[利用者所有 6] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 異なるプロジェクトの記録は同時に開始できます()
    {
        var user = new User("user-a");
        var development = user.RegisterProject("開発");
        var research = user.RegisterProject("調査");
        Assert.NotNull(development.Id);
        Assert.NotNull(research.Id);
        Assert.NotEqual(development.Id, research.Id);
        user.StartRecording(StartedAt, development);
        user.StartRecording(StartedAt, research);
        Assert.Equal(2, user.TimeRecords().Count);
        Assert.All(user.TimeRecords(), record => Assert.True(record.IsRecording));
        Assert.Equal(new[] { development.Id, research.Id }.Order(), user.TimeRecords().Select(record => record.Project?.Id).Order());
    }

    /// <summary>プロジェクト未指定の記録は複数同時に開始できます</summary>
    [Fact(Skip = "[利用者所有 7] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void プロジェクト未指定の記録は複数同時に開始できます()
    {
        var user = new User("user-a");
        user.StartRecording(StartedAt);
        user.StartRecording(StartedAt);
        Assert.Equal(2, user.TimeRecords().Count);
        Assert.All(user.TimeRecords(), record => { Assert.Null(record.Project); Assert.True(record.IsRecording); });
    }

    /// <summary>所属付きのプロジェクトと記録を本人の状態に一括追記します。</summary>
    [Fact(Skip = "[利用者所有 8] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 所属付きのプロジェクトと記録を一括追記すると本人の状態に追加されます()
    {
        var user = new User("user-a");
        var existingProject = user.RegisterProject("既存");
        var existingRecord = user.StartRecording(StartedAt, existingProject);
        var projectId = DifferentProjectId(existingProject.Id);
        var recordId = DifferentRecordId(existingRecord.Id);
        var project = new Project("開発", projectId);
        var record = new TimeRecord(recordId, StartedAt, EndedAt, project);
        user.Append([project], [record]);
        Assert.NotNull(existingProject.Id);
        Assert.Equal(2, user.Projects().Count);
        Assert.Contains(user.Projects(), item => item.Id == existingProject.Id);
        Assert.Contains(user.Projects(), item => item.Id == project.Id);
        Assert.Equal(2, user.TimeRecords().Count);
        Assert.Contains(user.TimeRecords(), item => item.Id == existingRecord.Id && item.Project?.Id == existingProject.Id);
        Assert.Contains(user.TimeRecords(), item => item.Id == record.Id && item.Project?.Id == project.Id);
    }

    /// <summary>所属付きのプロジェクトと記録で本人の状態を再構築します。</summary>
    [Fact(Skip = "[利用者所有 9] この例の Red 着手時に仮入口を対象の公開操作へ置き換えて解除します。")]
    public void 所属付きのプロジェクトと記録で再構築すると本人の状態が置き換わります()
    {
        var user = new User("user-a");
        var existingProject = user.RegisterProject("既存");
        var existingRecord = user.StartRecording(StartedAt, existingProject);
        var projectId = DifferentProjectId(existingProject.Id);
        var recordId = DifferentRecordId(existingRecord.Id);
        var project = new Project("開発", projectId);
        var record = new TimeRecord(recordId, StartedAt, EndedAt, project);
        user.Rebuild([project], [record]);
        Assert.Equal(project.Id, Assert.Single(user.Projects()).Id);
        Assert.Equal(project.Id, Assert.Single(user.TimeRecords()).Project?.Id);
        Assert.Equal(record.Id, Assert.Single(user.TimeRecords()).Id);
    }

    /// <summary>既存プロジェクトと異なる識別子を返します。</summary>
    /// <param name="existingId">既存プロジェクトの識別子。</param>
    /// <returns>既存識別子と異なる識別子。</returns>
    static string DifferentProjectId(string? existingId) => existingId == "project-a" ? "project-b" : "project-a";

    /// <summary>既存記録と異なる識別子を返します。</summary>
    /// <param name="existingId">既存記録の識別子。</param>
    /// <returns>既存識別子と異なる識別子。</returns>
    static Guid DifferentRecordId(Guid existingId)
    {
        var firstId = Guid.Parse("10000000-0000-4000-8000-000000000001");
        var secondId = Guid.Parse("10000000-0000-4000-8000-000000000002");
        return existingId == firstId ? secondId : firstId;
    }
}

/// <summary>未実装の利用者操作の仮入口です。公開APIの提案であり実装ではありません。</summary>
static class UserOwnershipProposals
{
    /// <summary>本人の状態にデータを追記する仮入口です。</summary>
    /// <param name="user">追記先の本人。</param>
    /// <param name="projects">追記するプロジェクト。</param>
    /// <param name="records">追記する作業記録。</param>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static void Append(this User user, IReadOnlyList<Project> projects, IReadOnlyList<TimeRecord> records) => throw new NotImplementedException();
    /// <summary>本人の状態を再構築する仮入口です。</summary>
    /// <param name="user">再構築する本人。</param>
    /// <param name="projects">置き換えるプロジェクト。</param>
    /// <param name="records">置き換える作業記録。</param>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static void Rebuild(this User user, IReadOnlyList<Project> projects, IReadOnlyList<TimeRecord> records) => throw new NotImplementedException();
    /// <summary>本人にプロジェクトを登録する仮入口です。</summary>
    /// <param name="user">登録する本人。</param>
    /// <param name="name">登録する名前。</param>
    /// <returns>識別子を持つ登録済みプロジェクトの仮の戻り値。</returns>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static Project RegisterProject(this User user, string name) => throw new NotImplementedException();
    /// <summary>本人のプロジェクトを取得する仮入口です。</summary>
    /// <param name="user">取得する本人。</param>
    /// <returns>本人のプロジェクトの仮の一覧。</returns>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static IReadOnlyList<Project> Projects(this User user) => throw new NotImplementedException();
    /// <summary>本人の記録を取得する仮入口です。</summary>
    /// <param name="user">取得する本人。</param>
    /// <returns>本人の作業記録の仮の一覧。</returns>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static IReadOnlyList<TimeRecord> TimeRecords(this User user) => throw new NotImplementedException();
    /// <summary>本人の作業記録を開始する仮入口です。</summary>
    /// <param name="user">開始する本人。</param>
    /// <param name="at">開始時刻。</param>
    /// <param name="project">本人の所属先。未指定の場合は null。</param>
    /// <returns>開始した記録の仮の戻り値。</returns>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static TimeRecord StartRecording(this User user, DateTimeOffset at, Project? project = null) => throw new NotImplementedException();
    /// <summary>本人の作業記録を終了する仮入口です。</summary>
    /// <param name="user">終了する本人。</param>
    /// <param name="record">本人の終了対象の記録。</param>
    /// <param name="at">終了時刻。</param>
    /// <returns>終了した記録の仮の戻り値。</returns>
    /// <exception cref="NotImplementedException">仮入口のため常に送出します。</exception>
    public static TimeRecord EndRecording(this User user, TimeRecord record, DateTimeOffset at) => throw new NotImplementedException();
}
/// <summary>他人のプロジェクトを指定した場合の仮の失敗型です。</summary>
sealed class ProjectNotOwnedException : Exception;
/// <summary>他人の記録を指定した場合の仮の失敗型です。</summary>
sealed class RecordNotOwnedException : Exception;
/// <summary>同じプロジェクトで二重開始した場合の仮の失敗型です。</summary>
sealed class AlreadyRecordingException : Exception;
