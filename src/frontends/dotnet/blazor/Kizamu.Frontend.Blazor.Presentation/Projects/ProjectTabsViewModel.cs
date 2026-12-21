using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクトタブの表示順、選択、移動先を管理します。</summary>
public sealed class ProjectTabsViewModel
{
    /// <summary>未指定タブを先頭とする、表示順のタブ一覧です。</summary>
    readonly List<Project?> tabs = [null];
    /// <summary>このログインに対応するプロジェクトサービスです。</summary>
    readonly IProjectGateway gateway;
    /// <summary>進行中または直前の一覧取得処理を表すタスクです。</summary>
    Task? projectLoad;

    /// <summary>未指定タブだけがある状態でプロジェクトタブを初期化します。</summary>
    /// <param name="gateway">プロジェクトの取得、登録、名前変更を行うサービス。</param>
    public ProjectTabsViewModel(IProjectGateway gateway)
    {
        this.gateway = gateway;
        Registration = new(gateway, AddProject);
        Rename = new(gateway);
    }

    /// <summary>同じ一覧へプロジェクトを追加する登録ダイアログの状態と操作を取得します。</summary>
    public ProjectRegistrationViewModel Registration { get; }

    /// <summary>プロジェクト名変更の対象、入力と保存操作を取得します。</summary>
    public ProjectRenameViewModel Rename { get; }

    /// <summary>先頭の未指定タブに続けて、登録したプロジェクトを表示順で取得します。</summary>
    public IReadOnlyList<Project?> Tabs => tabs;

    /// <summary>選択したプロジェクトを取得します。未指定タブの選択時はnullです。</summary>
    public Project? SelectedProject { get; private set; }

    /// <summary>通信に失敗し、プロジェクト一覧を確認できないかどうかを取得します。</summary>
    public bool IsListUnconfirmed { get; private set; }

    /// <summary>プロジェクト一覧を取得します。通信で取得できなければ未確認とし、取得中の場合は同じ応答を待ちます。</summary>
    /// <returns>一覧の取得と反映の完了。</returns>
    /// <remarks><see cref="ProjectListUnavailableException"/> だけを一覧未確認として扱い、そのほかの例外は呼び出し元へ伝えます。</remarks>
    /// <exception cref="Authentication.AuthenticationRequiredException">現在の利用者の認証を受け入れられず、再ログインが必要な場合。</exception>
    public Task LoadAsync()
    {
        if (projectLoad is { IsCompleted: false }) return projectLoad;
        return projectLoad = LoadProjectsAsync();
    }

    /// <summary>利用者のプロジェクト一覧を取得してタブに追加します。通信で取得できなければ一覧を未確認にします。</summary>
    /// <returns>取得結果の追加と一覧の確認状態の更新が完了するタスク。</returns>
    /// <remarks><see cref="ProjectListUnavailableException"/> 以外の例外は状態へ変換せず、呼び出し元へ伝えます。</remarks>
    /// <exception cref="Authentication.AuthenticationRequiredException">現在の利用者の認証が受け入れられず、再ログインが必要な場合。</exception>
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
    /// <param name="project">一覧で取得した、または登録操作で確定した追加候補のプロジェクト。</param>
    void AddProject(Project project)
    {
        if (project.Id is not null && tabs.Any(it => it?.Id == project.Id)) return;
        tabs.Add(project);
    }

    /// <summary>指定したプロジェクトの名前変更をサービスに要求します。</summary>
    /// <param name="project">名前を変更するプロジェクト。</param>
    /// <param name="name">新しい名前。</param>
    /// <returns>名前変更要求の完了を表すタスク。</returns>
    public Task RenameProjectAsync(Project project, string name) => gateway.RenameProjectAsync(project, name);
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
