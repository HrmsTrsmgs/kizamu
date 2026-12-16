using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation;

/// <summary>一回のログインで使用する記録画面とプロジェクトタブを管理します。</summary>
/// <param name="service">ログインした利用者の記録を操作するサービス。</param>
/// <param name="projects">ログインした利用者のプロジェクトを操作するサービス。</param>
public sealed class RecordingViewSession(ITimeRecordGateway service, IProjectGateway projects)
{
    /// <summary>ログインした利用者の記録画面を取得します。</summary>
    public TimeRecorderViewModel Recorder { get; } = new(service);

    /// <summary>現在のセッションで使うプロジェクト一覧、選択、登録フォームを取得します。</summary>
    public ProjectTabsViewModel ProjectTabs { get; } = new(projects);

    /// <summary>ログインした利用者の作業記録と登録プロジェクトを取得します。</summary>
    /// <returns>本人の作業記録と登録プロジェクト。</returns>
    public async Task<(ImmutableArray<TimeRecord> TimeRecords, ImmutableArray<Project> Projects)> GetExportDataAsync()
    {
        var timeRecords = await service.GetTimeRecordsAsync();
        var registeredProjects = await projects.GetProjectsAsync();

        return (
            (from timeRecord in timeRecords
             let projectId = timeRecord.Project?.Id
             let registeredProject = projectId is null
                 ? null
                 : registeredProjects.FirstOrDefault(project => project.Id == projectId)
             select registeredProject is null
                 ? timeRecord
                 : timeRecord.AssignProject(registeredProject)).ToImmutableArray(),
            registeredProjects);
    }
}
