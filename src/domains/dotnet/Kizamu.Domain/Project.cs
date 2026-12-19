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

    /// <summary>プロジェクトの名前を取得します。</summary>
    public string Name { get; } = name;

    /// <summary>プロジェクトがアーカイブ済みかどうかを取得または初期化します。</summary>
    public bool IsArchived { get; init; }

    /// <summary>保存済みプロジェクトの識別子を取得します。名前だけで作成した場合は <see langword="null"/> です。</summary>
    public string? Id { get; }
}
