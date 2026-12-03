using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Projects;

/// <summary>一人の利用者のプロジェクトを追加し、保存した内容を取り出すための保存先です。</summary>
public interface IProjectRepository
{
    /// <summary>取得時点で保存されているプロジェクトを配列に写します。</summary>
    /// <returns>取得時の一覧。まだ登録されていなければ空の配列。</returns>
    Project[] CopyAll();

    /// <summary>新しいプロジェクトをこの利用者の一覧に追加します。</summary>
    /// <param name="project">この保存先に登録するプロジェクト。</param>
    void Add(Project project);
}
