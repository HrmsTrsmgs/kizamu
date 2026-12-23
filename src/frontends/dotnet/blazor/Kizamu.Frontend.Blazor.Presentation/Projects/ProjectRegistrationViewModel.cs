using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;

namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>プロジェクト追加ダイアログの下書きと登録操作を管理します。</summary>
public sealed class ProjectRegistrationViewModel
{
    /// <summary>登録ダイアログに次に表示する通知の種類です。</summary>
    enum RegistrationResult
    {
        /// <summary>登録失敗と認証切れのどちらの通知も表示しません。</summary>
        None,
        /// <summary>登録結果を確認できず、入力を残して再試行できる状態です。</summary>
        Failed,
        /// <summary>現在の認証では操作を続行できず、再ログインが必要です。</summary>
        AuthenticationRequired,
    }

    /// <summary>直前の登録結果。通常の失敗と再認証要求を区別して画面に伝えます。</summary>
    RegistrationResult result;
    /// <summary>登録要求への応答を待っているかどうかを表します。</summary>
    bool isRegistering;
    /// <summary>ダイアログを閉じた後に完了した登録が新しい表示を閉じないよう識別します。</summary>
    Guid dialogId = Guid.NewGuid();
    /// <summary>このログインに対応するプロジェクトサービスです。</summary>
    readonly IProjectGateway gateway;
    /// <summary>サーバーで登録が確定したプロジェクトを一覧に追加する通知先です。</summary>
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

    /// <summary>追加ダイアログを閉じ、下書きを空にして登録失敗と再認証の通知を解除します。</summary>
    public void Cancel() => Close();

    /// <summary>入力した名前でプロジェクトを登録します。登録中の重複操作は無視し、成功時は結果を一覧へ通知します。登録を始めたダイアログが有効な場合は、成功時に入力を消して閉じ、失敗時は入力を保持します。</summary>
    /// <returns>登録を開始したダイアログを閉じた場合はtrue。それ以外はfalse。</returns>
    public async Task<bool> RegisterAsync()
    {
        if (isRegistering) return false;
        isRegistering = true;
        var requestedDialogId = dialogId;
        Project project;
        try
        {
            project = await gateway.RegisterProjectAsync(ProjectName);
        }
        catch (AuthenticationRequiredException)
        {
            result = RegistrationResult.AuthenticationRequired;
            return false;
        }
        catch
        {
            if (dialogId == requestedDialogId) result = RegistrationResult.Failed;
            return false;
        }
        finally
        {
            isRegistering = false;
        }
        addProject(project);
        if (dialogId != requestedDialogId) return false;
        Close();
        return true;
    }

    /// <summary>ダイアログを閉じ、下書きを空にして登録失敗と再認証の通知を解除します。</summary>
    void Close()
    {
        dialogId = Guid.NewGuid();
        ProjectName = "";
        result = RegistrationResult.None;
        IsOpen = false;
    }
}
