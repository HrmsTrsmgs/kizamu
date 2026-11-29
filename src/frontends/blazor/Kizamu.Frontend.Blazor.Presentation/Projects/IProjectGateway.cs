using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>ログインした利用者のプロジェクトを操作します。</summary>
public interface IProjectGateway
{
    /// <summary>指定した名前のプロジェクトを登録します。</summary>
    /// <param name="name">登録する名前。</param>
    /// <returns>登録されたプロジェクト。</returns>
    Task<Project> RegisterProjectAsync(string name);
}
