using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクトタブの表示順、選択、移動先を管理します。</summary>
public sealed class ProjectTabsViewModel
{
    /// <summary>未指定タブを先頭に置き、登録したプロジェクトを末尾へ追加します。</summary>
    readonly List<Project?> tabs = [null];

    /// <summary>未指定タブだけがある状態でプロジェクトタブを初期化します。</summary>
    public ProjectTabsViewModel() => Registration = new(tabs.Add);

    /// <summary>同じ一覧へプロジェクトを追加する登録ダイアログの状態と操作を取得します。</summary>
    public ProjectRegistrationViewModel Registration { get; }

    /// <summary>先頭の未指定タブに続けて、登録したプロジェクトを表示順で取得します。</summary>
    public IReadOnlyList<Project?> Tabs => tabs;

    /// <summary>選択したプロジェクトを取得します。</summary>
    public Project? SelectedProject { get; private set; }

    /// <summary>表示するプロジェクトを選択します。</summary>
    /// <param name="project">選択するプロジェクト。未指定の場合はnull。</param>
    public void SelectProject(Project? project) => SelectedProject = project;

    /// <summary>一つ前のタブの位置を取得します。先頭からは末尾へ移動します。</summary>
    /// <param name="tabIndex"><see cref="Tabs"/> 内でフォーカスされているタブの位置。</param>
    /// <returns><see cref="Tabs"/> 内の移動先の位置。</returns>
    public int GetPreviousTabIndex(int tabIndex) => tabIndex is 0 ? tabs.Count - 1 : tabIndex - 1;

    /// <summary>一つ後のタブの位置を取得します。末尾からは先頭へ移動します。</summary>
    /// <param name="tabIndex"><see cref="Tabs"/> 内でフォーカスされているタブの位置。</param>
    /// <returns><see cref="Tabs"/> 内の移動先の位置。</returns>
    public int GetNextTabIndex(int tabIndex) => (tabIndex + 1) % tabs.Count;
}
