namespace Kizamu.Domain;

/// <summary>作業時間の記録先となるプロジェクトを表します。</summary>
public sealed record Project
{
    /// <summary>プロジェクトを指定した名前で作成します。識別子は持ちません。</summary>
    /// <param name="name">プロジェクトの名前。</param>
    public Project(string name)
    {
        Name = name;
    }

    /// <summary>保存済みプロジェクトを指定した名前と識別子で復元します。</summary>
    /// <param name="name">プロジェクトの名前。</param>
    /// <param name="id">保存済みプロジェクトの識別子。</param>
    public Project(string name, string id) : this(name)
    {
        Id = id;
    }

    /// <summary>プロジェクトの名前を取得します。</summary>
    public string Name { get; }

    /// <summary>プロジェクトがアーカイブ済みかどうかを取得または初期化します。</summary>
    public bool IsArchived { get; init; }

    /// <summary>保存済みプロジェクトの識別子を取得します。名前だけで作成した場合は <see langword="null"/> です。</summary>
    public string? Id { get; }

    /// <summary>指定したプロジェクトが同じプロジェクトかどうかを判定します。</summary>
    /// <param name="other">比較する対象のプロジェクト。</param>
    /// <returns>
    /// 識別子を持つ場合は、識別子が一致するプロジェクトのとき <see langword="true"/> です。
    /// 識別子を持たない場合は、同じインスタンスのときだけ <see langword="true"/> です。
    /// </returns>
    public bool Equals(Project? other) =>
        Id is null ? ReferenceEquals(this, other) : other?.Id == Id;

    /// <summary>等価性と整合するハッシュコードを取得します。</summary>
    /// <returns>識別子を持つ場合は識別子のハッシュコード、持たない場合はインスタンスごとのハッシュコードです。</returns>
    public override int GetHashCode() =>
        Id?.GetHashCode() ?? base.GetHashCode();
}
