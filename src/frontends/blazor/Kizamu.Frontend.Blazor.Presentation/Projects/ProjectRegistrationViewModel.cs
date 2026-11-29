using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト追加ダイアログの下書きと登録操作を管理します。</summary>
public sealed class ProjectRegistrationViewModel
{
    readonly IProjectGateway gateway;
    readonly Action<Project> addProject;

    /// <summary>登録が確定したプロジェクトを一覧へ渡す操作を受け取ります。</summary>
    /// <param name="gateway">プロジェクトの登録を行うサービス。</param>
    /// <param name="addProject">登録先の一覧に追加する操作。</param>
    internal ProjectRegistrationViewModel(IProjectGateway gateway, Action<Project> addProject)
    {
        this.gateway = gateway;
        this.addProject = addProject;
    }

    /// <summary>追加ダイアログを表示するかどうかを取得します。</summary>
    public bool IsOpen { get; private set; }

    /// <summary>登録する名前の下書きを取得または設定します。</summary>
    public string ProjectName { get; set; } = "";

    /// <summary>下書きを保ったまま追加ダイアログを開きます。</summary>
    public void Open() => IsOpen = true;

    /// <summary>下書きを空にして追加ダイアログを閉じます。</summary>
    public void Cancel() => Close();

    /// <summary>入力した名前でプロジェクトを登録し、下書きを空にしてダイアログを閉じます。</summary>
    /// <returns>登録操作の完了。</returns>
    public async Task RegisterAsync()
    {
        addProject(await gateway.RegisterProjectAsync(ProjectName));
        Close();
    }

    // ダイアログを閉じる際は下書きを破棄します。
    void Close()
    {
        ProjectName = "";
        IsOpen = false;
    }
}
