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

    /// <summary>プロジェクト一覧を取得します。通信で取得できなければ未確認とし、取得中の場合は同じ応答を待ちます。</summary>
    /// <returns>一覧の取得と反映の完了。</returns>
    /// <exception cref="Authentication.AuthenticationRequiredException">現在の利用者の認証を受け入れられず、再ログインが必要な場合。</exception>
    public Task LoadAsync()
    {
        if (projectLoad is { IsCompleted: false }) return projectLoad;
        return projectLoad = LoadProjectsAsync();
    }

    /// <summary>一覧の取得結果を反映し、通信失敗だけを未確認として扱います。</summary>
    async Task LoadProjectsAsync()
    {
        try
        {
            projects.AddRange(await gateway.GetProjectsAsync());
            IsListUnconfirmed = false;
        }
        catch (ProjectListUnavailableException)
        {
            IsListUnconfirmed = true;
        }
    }

    /// <summary>表示するプロジェクトを選択します。</summary>
    /// <param name="project">選択するプロジェクト。未指定の場合はnull。</param>
    public void SelectProject(Project? project) => SelectedProject = project;
}
