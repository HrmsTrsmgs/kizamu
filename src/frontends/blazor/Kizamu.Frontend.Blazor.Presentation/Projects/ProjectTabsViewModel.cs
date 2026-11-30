using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト一覧とタブの選択を管理します。</summary>
public sealed class ProjectTabsViewModel
{
    readonly List<Project> projects = [];
    readonly IProjectGateway gateway;

    /// <summary>選択されていない空のプロジェクト一覧を用意します。</summary>
    /// <param name="gateway">プロジェクトの取得と登録を行うサービス。</param>
    public ProjectTabsViewModel(IProjectGateway gateway)
    {
        this.gateway = gateway;
        Registration = new(gateway, projects.Add);
    }

    /// <summary>同じ一覧へプロジェクトを追加する登録ダイアログの状態と操作を取得します。</summary>
    public ProjectRegistrationViewModel Registration { get; }

    /// <summary>取得または登録したプロジェクトを取得します。</summary>
    public IReadOnlyList<Project> Projects => projects;

    /// <summary>選択したプロジェクトを取得します。</summary>
    public Project? SelectedProject { get; private set; }

    /// <summary>プロジェクト一覧を取得します。</summary>
    /// <returns>一覧の取得と反映の完了。</returns>
    public async Task LoadAsync() => projects.AddRange(await gateway.GetProjectsAsync());

    /// <summary>表示するプロジェクトを選択します。</summary>
    /// <param name="project">選択するプロジェクト。未指定の場合はnull。</param>
    public void SelectProject(Project? project) => SelectedProject = project;
}
