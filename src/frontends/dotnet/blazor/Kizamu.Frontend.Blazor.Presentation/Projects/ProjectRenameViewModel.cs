using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト名変更ダイアログの対象と入力状態を管理します。</summary>
public sealed class ProjectRenameViewModel
{
    /// <summary>名前変更要求を行うサービスです。</summary>
    readonly IProjectGateway gateway;

    /// <summary>名前変更要求を行うプロジェクトサービスを受け取ります。</summary>
    /// <param name="gateway">ログイン中の利用者のプロジェクト名変更を行うサービス。</param>
    public ProjectRenameViewModel(IProjectGateway gateway) => this.gateway = gateway;

    /// <summary>名前を変更する対象を取得します。対象が選ばれていない場合はnullです。</summary>
    public Project? TargetProject { get; private set; }

    /// <summary>名前変更の下書きを取得または設定します。</summary>
    public string ProjectName { get; set; } = "";

    /// <summary>指定したプロジェクトの名前変更を開始します。</summary>
    /// <param name="project">名前を変更するプロジェクト。</param>
    public void Open(Project project)
    {
        TargetProject = project;
        ProjectName = project.Name;
    }

    /// <summary>選択中のプロジェクトと入力した名前で名前変更を要求します。</summary>
    /// <remarks>名前変更の対象を選択した状態で呼び出します。</remarks>
    /// <returns>名前変更要求が完了するタスク。</returns>
    public Task RenameAsync() => gateway.RenameProjectAsync(TargetProject!, ProjectName);
}
