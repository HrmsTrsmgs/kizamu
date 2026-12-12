using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>利用者ごとにプロジェクトの保存先を分離します。</summary>
public interface IUserProjectRepositoryProvider
{
    /// <summary>指定した利用者に属するプロジェクトの保存先を取得します。</summary>
    /// <param name="user">保存先の所有者。</param>
    /// <returns>指定した利用者のプロジェクトの追加、取得、置き換えに使う保存先。</returns>
    IProjectRepository For(User user);
}
