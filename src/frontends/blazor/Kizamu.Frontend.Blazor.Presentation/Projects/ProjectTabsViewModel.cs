using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト一覧とタブの選択を管理します。</summary>
public sealed class ProjectTabsViewModel
{
    readonly List<Project> projects = [];
    readonly IProjectGateway gateway;
    Task? projectLoad;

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

    /// <summary>通信に失敗し、プロジェクト一覧を確認できないかどうかを取得します。</summary>
    public bool IsListUnconfirmed { get; private set; }

    /// <summary>プロジェクト一覧を取得します。取得中の場合はその応答を待ちます。</summary>
    /// <returns>一覧の取得と反映の完了。</returns>
    public Task LoadAsync()
    {
        if (projectLoad is { IsCompleted: false }) return projectLoad;
        return projectLoad = LoadProjectsAsync();
    }

    async Task LoadProjectsAsync()
    {
        projects.AddRange(await gateway.GetProjectsAsync());
        IsListUnconfirmed = false;
    }

    /// <summary>表示するプロジェクトを選択します。</summary>
    /// <param name="project">選択するプロジェクト。未指定の場合はnull。</param>
    public void SelectProject(Project? project) => SelectedProject = project;

    /// <summary>プロジェクト一覧を確認できなかったことを示します。</summary>
    public void MarkListUnconfirmed() => IsListUnconfirmed = true;
}
