using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>一人の利用者のプロジェクトを追加し、保存した内容の取り出しと置き換えを行うための保存先です。</summary>
public interface IProjectRepository
{
    /// <summary>登録済みのプロジェクトを登録順に列挙します。登録がなければ空です。</summary>
    IEnumerable<Project> All { get; }

    /// <summary>新しいプロジェクトをこの利用者の一覧に追加します。</summary>
    /// <param name="project">この保存先に登録するプロジェクト。</param>
    void Add(Project project);

    /// <summary>同じ識別子で保存済みのプロジェクトを、渡された内容で置き換えます。登録順は保たれます。</summary>
    /// <param name="project">置き換え後のプロジェクト。識別子で置き換え対象を決めます。</param>
    /// <returns>同じ識別子のプロジェクトがあれば true、なければ一覧を変更せず false。</returns>
    bool TryReplace(Project project);
}
