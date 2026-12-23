using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Authentication;

/// <summary>ログイン中の記録画面のセッションと再ログインの案内を管理します。</summary>
/// <param name="createTimeRecords">ログインの認証結果に対応する記録サービスの生成元。</param>
/// <param name="createProjects">ログインの認証結果に対応するプロジェクトサービスの生成元。</param>
public sealed class RecordingSessionViewModel(
    Func<string, ITimeRecordGateway> createTimeRecords,
    Func<string, IProjectGateway> createProjects)
{
    /// <summary>ログイン中の利用者のセッションを取得します。未ログインの場合はnullです。</summary>
    public RecordingViewSession? Session { get; private set; }

    /// <summary>通信で認証切れが判明し、再ログインの案内を表示するかどうかを取得します。</summary>
    public bool IsAuthenticationRequired { get; private set; }

    /// <summary>IDトークンに対応するセッションを開いて一覧を読み込みます。ログイン済みなら現在のセッションを保ちます。</summary>
    /// <param name="token">ログイン時に受け取った認証結果。</param>
    /// <returns>初回のプロジェクト一覧取得とセッション状態の更新の完了。</returns>
    public async Task SignInAsync(string token)
    {
        if (Session is not null) return;
        IsAuthenticationRequired = false;
        var currentSession = new RecordingViewSession(createTimeRecords(token), createProjects(token));
        Session = currentSession;
        try
        {
            await currentSession.ProjectTabs.LoadAsync();
        }
        catch (AuthenticationRequiredException)
        {
            RequireAuthentication(currentSession);
        }
    }

    /// <summary>指定したセッションの記録を取得し、それが現在のセッションで認証切れの場合は再ログインを求めます。</summary>
    /// <param name="currentSession">一覧を取得するセッション。</param>
    /// <returns>一覧取得とセッション状態の更新の完了。</returns>
    public async Task LoadRecordsAsync(RecordingViewSession currentSession)
    {
        await currentSession.Recorder.LoadAsync();
        RequireAuthenticationIfNeeded(currentSession);
    }

    /// <summary>選択中のプロジェクト、または未指定の記録を開始または終了し、必要なら再認証を求めます。</summary>
    /// <param name="currentSession">タブの選択と記録操作を扱うセッション。</param>
    /// <returns>記録操作とセッション状態の更新の完了。</returns>
    public async Task ToggleSelectedRecordingAsync(RecordingViewSession currentSession)
    {
        if (currentSession.ProjectTabs.SelectedProject is { } project)
        {
            await currentSession.Recorder.ToggleRecordingAsync(project);
            RequireAuthenticationIfNeeded(currentSession);
        }
        else
        {
            await ToggleRecordingAsync(currentSession);
        }
    }

    /// <summary>指定したセッションで記録を開始または終了し、それが現在のセッションで認証切れの場合は再ログインを求めます。</summary>
    /// <param name="currentSession">記録を操作するセッション。</param>
    /// <returns>記録操作とセッション状態の更新の完了。</returns>
    public async Task ToggleRecordingAsync(RecordingViewSession currentSession)
    {
        await currentSession.Recorder.ToggleRecordingAsync();
        RequireAuthenticationIfNeeded(currentSession);
    }

    /// <summary>指定プロジェクトの進行中の記録を終了し、現在のセッションで認証切れの場合は再ログインを求めます。</summary>
    /// <param name="currentSession">記録を操作するセッション。</param>
    /// <param name="project">終了する記録が所属するプロジェクト。</param>
    /// <returns>記録操作とセッション状態の更新の完了。</returns>
    public async Task EndRecordingAsync(RecordingViewSession currentSession, Project project)
    {
        await currentSession.Recorder.EndProjectRecordingAsync(project);
        RequireAuthenticationIfNeeded(currentSession);
    }

    /// <summary>指定したセッションの記録操作が再認証を要求し、それが現在のセッションの場合だけセッションを閉じ、再ログインを案内します。</summary>
    /// <param name="currentSession">記録操作が完了したセッション。</param>
    void RequireAuthenticationIfNeeded(RecordingViewSession currentSession)
    {
        if (currentSession.Recorder.IsAuthenticationRequired)
            RequireAuthentication(currentSession);
    }

    /// <summary>現在のセッションを手放し、利用者の記録とプロジェクトの状態を画面から取り除きます。</summary>
    public void SignOut() => Session = null;

    /// <summary>指定したセッションでプロジェクトを登録し、それが現在のセッションで認証切れの場合は再ログインを求めます。</summary>
    /// <param name="currentSession">登録要求を開始するセッション。</param>
    /// <returns>登録を開始したダイアログを閉じた場合はtrue。それ以外はfalse。</returns>
    public async Task<bool> RegisterProjectAsync(RecordingViewSession currentSession)
    {
        var closed = await currentSession.ProjectTabs.Registration.RegisterAsync();
        if (currentSession.ProjectTabs.Registration.IsAuthenticationRequired)
            RequireAuthentication(currentSession);
        return closed;
    }

    /// <summary>通知元が現在のセッションの場合にだけセッションを閉じ、再ログインを案内します。</summary>
    /// <param name="expiredSession">再ログインを要求したセッション。</param>
    public void RequireAuthentication(RecordingViewSession expiredSession)
    {
        if (Session != expiredSession) return;
        Session = null;
        IsAuthenticationRequired = true;
    }
}
