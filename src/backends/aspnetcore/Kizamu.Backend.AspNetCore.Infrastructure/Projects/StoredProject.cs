namespace Kizamu.Backend.AspNetCore.Infrastructure.Projects;

/// <summary>プロジェクトの識別子・名前と、登録した利用者をSQLiteの一行に対応付けます。</summary>
/// <param name="id">プロジェクトの識別子。</param>
/// <param name="name">プロジェクトの名前。</param>
/// <param name="userId">プロジェクトを登録した利用者の識別子。</param>
internal sealed class StoredProject(string id, string name, string userId)
{
    /// <summary>SQLiteが生成する保存行の主キーです。登録順の並びに使います。</summary>
    public long Sequence { get; private set; }

    /// <summary>プロジェクトを識別する識別子を取得します。</summary>
    public string Id { get; init; } = id;

    /// <summary>プロジェクトの名前を取得します。</summary>
    public string Name { get; init; } = name;

    /// <summary>プロジェクトを登録した利用者の識別子を取得します。所有者のないプロジェクトは保存しません。</summary>
    public string UserId { get; init; } = userId;
}
