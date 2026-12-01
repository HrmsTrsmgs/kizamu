using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト追加ダイアログの下書きと登録操作を管理します。</summary>
public sealed class ProjectRegistrationViewModel
{
    enum RegistrationResult
    {
        None,
        Failed,
        AuthenticationRequired,
    }

    RegistrationResult result;
    bool isRegistering;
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

    /// <summary>直前の登録操作に失敗したかどうかを取得します。</summary>
    public bool IsRegistrationFailed => result == RegistrationResult.Failed;

    /// <summary>登録を続けるために再ログインが必要かどうかを取得します。</summary>
    public bool IsAuthenticationRequired => result == RegistrationResult.AuthenticationRequired;

    /// <summary>登録する名前の下書きを取得または設定します。</summary>
    public string ProjectName { get; set; } = "";

    /// <summary>下書きを保ったまま追加ダイアログを開きます。</summary>
    public void Open() => IsOpen = true;

    /// <summary>下書きを空にして追加ダイアログを閉じます。</summary>
    public void Cancel() => Close();

    /// <summary>入力した名前で登録します。登録中の重複した操作は無視し、成功時は下書きを破棄して閉じ、失敗時は入力を保持します。</summary>
    /// <returns>登録操作の完了。</returns>
    public async Task RegisterAsync()
    {
        if (isRegistering) return;
        isRegistering = true;
        Project project;
        try
        {
            project = await gateway.RegisterProjectAsync(ProjectName);
        }
        catch (AuthenticationRequiredException)
        {
            result = RegistrationResult.AuthenticationRequired;
            return;
        }
        catch
        {
            result = RegistrationResult.Failed;
            return;
        }
        finally
        {
            isRegistering = false;
        }
        addProject(project);
        Close();
    }

    // ダイアログを閉じる際は下書きを破棄します。
    void Close()
    {
        ProjectName = "";
        result = RegistrationResult.None;
        IsOpen = false;
    }
}
