namespace Kizamu.Domain;

/// <summary>作業時間の記録先となるプロジェクトを表します。</summary>
/// <param name="name">プロジェクトの名前。</param>
public sealed class Project(string name)
{
    /// <summary>保存済みプロジェクトを指定した名前と識別子で復元します。</summary>
    /// <param name="name">プロジェクトの名前。</param>
    /// <param name="id">保存済みプロジェクトの識別子。</param>
    public Project(string name, string id) : this(name)
    {
        Id = id;
    }

    /// <summary>アーカイブ済みの同じプロジェクトを作成します。</summary>
    /// <param name="project">アーカイブするプロジェクト。</param>
    Project(Project project) : this(project.Name)
    {
        Id = project.Id;
        archived = true;
    }

    /// <summary>アーカイブ状態。</summary>
    readonly bool archived;

    /// <summary>プロジェクトの名前を取得します。</summary>
    public string Name { get; } = name;

    /// <summary>保存済みプロジェクトの識別子を取得します。名前だけで作成した場合は <see langword="null"/> です。</summary>
    public string? Id { get; }

    /// <summary>このプロジェクトがアーカイブ済みかどうかを確認します。</summary>
    /// <returns>アーカイブ済みなら <see langword="true"/>。</returns>
    public bool IsArchived() => archived;

    /// <summary>保存済みのプロジェクトをアーカイブします。</summary>
    /// <returns>元の識別子と名前を保持したアーカイブ済みのプロジェクト。</returns>
    public Project Archive() => new(this);
}
