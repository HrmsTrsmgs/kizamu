using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation;

/// <summary>ログイン中に使用する記録画面とプロジェクトタブを管理します。</summary>
public sealed class RecordingViewSession
{
    bool followsInitialRecorder = true;

    /// <summary>現在表示する記録画面を取得します。未ログインの場合は <see langword="null"/> です。</summary>
    public ITimeRecorderViewModel? Recorder { get; private set; }

    /// <summary>現在のセッションで使うプロジェクト一覧、選択、登録フォームを取得します。</summary>
    public ProjectTabsViewModel ProjectTabs { get; private set; } = new();

    /// <summary>利用者がログインまたはログアウトするまでは、呼び出し側が指定する記録画面を表示します。</summary>
    /// <param name="recorder">初期表示に使う記録画面。未ログインの場合は <see langword="null"/>。</param>
    public void SetInitialRecorder(ITimeRecorderViewModel? recorder)
    {
        if (followsInitialRecorder) Recorder = recorder;
    }

    /// <summary>認証済みのサービスを使う新しい記録画面を開きます。</summary>
    /// <param name="service">ログインした利用者の記録を操作するサービス。</param>
    public void SignIn(ITimeRecordGateway service)
    {
        followsInitialRecorder = false;
        Recorder = new TimeRecorderViewModel(service);
    }

    /// <summary>記録画面を閉じ、プロジェクトの選択と登録内容を破棄します。</summary>
    public void SignOut()
    {
        followsInitialRecorder = false;
        Recorder = null;
        ProjectTabs = new();
    }
}
