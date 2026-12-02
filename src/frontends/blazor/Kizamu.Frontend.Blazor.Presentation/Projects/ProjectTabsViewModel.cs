using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト一覧とタブの選択を管理します。</summary>
public sealed class ProjectTabsViewModel
{
    /// <summary>取得した順に保持し、ダイアログで登録が確定したプロジェクトを末尾に追加します。</summary>
    readonly List<Project> projects = [];
    /// <summary>このログインに対応するプロジェクトサービスです。</summary>
    readonly IProjectGateway gateway;
    /// <summary>一覧の取得中に再度要求された場合、同じ処理の完了を待つためのタスクです。</summary>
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

    /// <summary>取得したプロジェクトを応答順に追加し、一覧の未確認状態を解除します。</summary>
    async Task LoadProjectsAsync()
    {
        foreach (var project in await gateway.GetProjectsAsync())
            AddProject(project);
        IsListUnconfirmed = false;
    }

    /// <summary>保存済み識別子が重複する項目を除き、ID未設定の項目も一覧へ追加します。</summary>
    void AddProject(Project project)
    {
        if (project.Id is not null && projects.Any(it => it.Id == project.Id)) return;
        projects.Add(project);
    }

    /// <summary>表示するプロジェクトを選択します。</summary>
    /// <param name="project">選択するプロジェクト。未指定の場合はnull。</param>
    public void SelectProject(Project? project) => SelectedProject = project;

    /// <summary>プロジェクト一覧を確認できなかったことを示します。</summary>
    public void MarkListUnconfirmed() => IsListUnconfirmed = true;
}
