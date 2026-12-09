using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>プロジェクトを操作する範囲を認証済み利用者の保存先に限定します。</summary>
/// <param name="repositoryProvider">対象利用者の保存先を取得するためのプロバイダー。</param>
public sealed class ProjectOperationsFactory(IUserProjectRepositoryProvider repositoryProvider)
{
    /// <summary>指定した利用者のプロジェクトを操作するための窓口を取得します。</summary>
    /// <param name="user">登録または一覧取得を行う利用者。</param>
    /// <returns>本人のプロジェクトの保存先を使う操作。</returns>
    public ProjectOperations For(User user) => new(repositoryProvider.For(user));
}
