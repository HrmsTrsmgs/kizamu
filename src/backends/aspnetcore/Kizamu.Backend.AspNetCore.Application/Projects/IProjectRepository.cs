using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>一人の利用者のプロジェクトを追加し、保存した内容を取り出すための保存先です。</summary>
public interface IProjectRepository
{
    /// <summary>登録済みのプロジェクトを登録順に列挙します。登録がなければ空です。</summary>
    IEnumerable<Project> All { get; }

    /// <summary>新しいプロジェクトをこの利用者の一覧に追加します。</summary>
    /// <param name="project">この保存先に登録するプロジェクト。</param>
    void Add(Project project);
}
