using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation;

/// <summary>一回のログインで使用する記録画面とプロジェクトタブを管理します。</summary>
/// <param name="service">ログインした利用者の記録を操作するサービス。</param>
public sealed class RecordingViewSession(ITimeRecordGateway service)
{
    /// <summary>ログインした利用者の記録画面を取得します。</summary>
    public TimeRecorderViewModel Recorder { get; } = new(service);

    /// <summary>現在のセッションで使うプロジェクト一覧、選択、登録フォームを取得します。</summary>
    public ProjectTabsViewModel ProjectTabs { get; } = new();
}
