using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト名変更ダイアログの対象と入力状態を管理します。</summary>
public sealed class ProjectRenameViewModel
{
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
}
