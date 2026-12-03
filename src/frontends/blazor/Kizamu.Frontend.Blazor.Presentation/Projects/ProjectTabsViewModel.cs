using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクトタブの表示順、選択、移動先を管理します。</summary>
public sealed class ProjectTabsViewModel
{
    /// <summary>未指定タブを先頭に置き、取得・登録したプロジェクトを末尾に追加します。</summary>
    readonly List<Project?> tabs = [null];
    /// <summary>このログインに対応するプロジェクトサービスです。</summary>
    readonly IProjectGateway gateway;
    /// <summary>一覧の取得中に再度要求された場合、同じ処理の完了を待つためのタスクです。</summary>
    Task? projectLoad;

    /// <summary>未指定タブだけがある状態でプロジェクトタブを初期化します。</summary>
    /// <param name="gateway">プロジェクトの取得と登録を行うサービス。</param>
    public ProjectTabsViewModel(IProjectGateway gateway)
    {
        this.gateway = gateway;
        Registration = new(gateway, AddProject);
    }

    /// <summary>同じ一覧へプロジェクトを追加する登録ダイアログの状態と操作を取得します。</summary>
    public ProjectRegistrationViewModel Registration { get; }

    /// <summary>先頭の未指定タブに続けて、登録したプロジェクトを表示順で取得します。</summary>
    public IReadOnlyList<Project?> Tabs => tabs;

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
            foreach (var project in await gateway.GetProjectsAsync())
                AddProject(project);
            IsListUnconfirmed = false;
        }
        catch (ProjectListUnavailableException)
        {
            IsListUnconfirmed = true;
        }
    }

    /// <summary>保存済み識別子が重複する項目を除き、ID未設定の項目も一覧へ追加します。</summary>
    void AddProject(Project project)
    {
        if (project.Id is not null && tabs.Any(it => it?.Id == project.Id)) return;
        tabs.Add(project);
    }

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
