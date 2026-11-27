using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>プロジェクトごとに終了操作の対象となる記録の割り当てを管理します。</summary>
internal sealed class TimeRecordEndTargetTracker
{
    readonly Dictionary<ProjectTabKey, Guid> projectTargetIds = [];

    /// <summary>プロジェクト未指定も辞書のキーとして表し、各タブの終了対象を同じ方法で保持します。</summary>
    readonly record struct ProjectTabKey(Project? Project);

    /// <summary>対象プロジェクトの終了対象を、現在の記録一覧から取得します。</summary>
    /// <param name="project">対象プロジェクト。未指定の場合はnull。</param>
    /// <param name="records">現在の記録一覧。</param>
    /// <returns>割り当てた記録が一覧にあればその記録、なければnull。</returns>
    public TimeRecord? FindEndTarget(Project? project, IReadOnlyList<TimeRecord> records) =>
        GetTargetId(project) is { } id ? records.FirstOrDefault(record => record.Id == id) : null;

    /// <summary>開始元のプロジェクトに、確定した記録を終了対象として割り当てます。</summary>
    /// <param name="project">開始元のプロジェクト。未指定の場合はnull。</param>
    /// <param name="record">確定した開始記録。</param>
    public void Assign(Project? project, TimeRecord record) => SetTargetId(project, record.Id);

    /// <summary>終了元のプロジェクトの終了対象を解除します。</summary>
    /// <param name="project">終了元のプロジェクト。未指定の場合はnull。</param>
    public void Unassign(Project? project) => SetTargetId(project, null);

    /// <summary>合成済みの一覧に合わせて、各プロジェクトの終了対象を更新します。</summary>
    /// <param name="selectedProject">一覧の応答時点で選択中のプロジェクト。未指定の場合はnull。</param>
    /// <param name="records">取得中の操作結果を反映した記録一覧。</param>
    /// <param name="updatesDuringLoad">一覧取得中に確定した操作結果。</param>
    public void Reconcile(
        Project? selectedProject,
        IReadOnlyList<TimeRecord> records,
        IReadOnlyList<TimeRecord> updatesDuringLoad)
    {
        var targetId = FindTargetIdAfterLoad(selectedProject, records, updatesDuringLoad);
        ClearUnavailableTargets(records);
        SetTargetId(selectedProject, targetId);
    }

    Guid? GetTargetId(Project? project) =>
        projectTargetIds.TryGetValue(new(project), out var id) ? id : null;

    /// <summary>要求元の終了対象を設定し、対象がなければ割り当てを解除します。</summary>
    void SetTargetId(Project? project, Guid? id)
    {
        var key = new ProjectTabKey(project);
        if (id is { } targetId)
            projectTargetIds[key] = targetId;
        else
            projectTargetIds.Remove(key);
    }

    /// <summary>タブを切り替えても古い終了対象が復活しないよう、未終了と確認できない割り当てを全タブで解除します。</summary>
    void ClearUnavailableTargets(IReadOnlyList<TimeRecord> records)
    {
        var activeIds =
            (from record in records
             where record.IsRecording
             select record.Id).ToHashSet();

        var unavailableProjects =
            from assignment in projectTargetIds
            where !activeIds.Contains(assignment.Value)
            select assignment.Key;

        foreach (var project in unavailableProjects.ToArray())
        {
            projectTargetIds.Remove(project);
        }
    }

    /// <summary>一覧取得中に操作した終了対象を優先し、それ以外は選択中の対象に割り当てられる最初の未終了記録を選びます。</summary>
    Guid? FindTargetIdAfterLoad(
        Project? selectedProject,
        IReadOnlyList<TimeRecord> records,
        IReadOnlyList<TimeRecord> updatesDuringLoad)
    {
        var currentId = GetTargetId(selectedProject);
        if (updatesDuringLoad.Any(record => record.Id == currentId && record.IsRecording))
        {
            return currentId;
        }

        var availableRecords =
            from record in records
            where record.IsRecording
            where record.Id == currentId || !projectTargetIds.ContainsValue(record.Id)
            select record;

        return availableRecords.FirstOrDefault()?.Id;
    }
}
