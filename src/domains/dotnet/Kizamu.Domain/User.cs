namespace Kizamu.Domain;

/// <summary>作業時間を記録する利用者を表します。</summary>
/// <param name="Id">利用者の識別子。</param>
public sealed record User(string Id)
{
    /// <summary>本人が登録したプロジェクトを保持します。</summary>
    readonly List<Project> projects = [];

    /// <summary>本人が登録したプロジェクトの一覧を取得します。</summary>
    public IReadOnlyList<Project> Projects => projects;

    /// <summary>指定された名前のプロジェクトを本人に登録します。</summary>
    /// <param name="name">登録するプロジェクトの名前。</param>
    /// <returns>識別子を持つ登録済みプロジェクト。</returns>
    public Project RegisterProject(string name)
    {
        var project = new Project(name, Guid.NewGuid().ToString());
        projects.Add(project);
        return project;
    }

    /// <summary>登録内容にかかわらず識別子で利用者を比較します。</summary>
    /// <param name="other">比較する利用者。</param>
    /// <returns>識別子が等しい場合は true。</returns>
    public bool Equals(User? other) => other is not null && Id == other.Id;

    /// <summary>利用者の識別子に基づくハッシュコードを取得します。</summary>
    /// <returns>識別子のハッシュコード。</returns>
    public override int GetHashCode() => Id.GetHashCode();
}
