using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>検証済みの利用者が所有する作業記録を開始・終了し、所属を割り当て、一覧取得します。</summary>
/// <param name="timeProvider">記録の開始・終了時刻の取得元。</param>
/// <param name="repository">利用者本人の作業記録の保存先。</param>
/// <param name="projects">利用者本人が登録したプロジェクトの保存先。</param>
public sealed class TimeRecordOperations(
    TimeProvider timeProvider,
    ITimeRecordRepository repository,
    IProjectRepository projects)
{
    /// <summary>利用者の新しい作業記録を開始し、保存します。</summary>
    /// <param name="projectId">記録先のプロジェクト識別子。省略時は未指定の記録を開始します。</param>
    /// <returns>開始した作業記録。</returns>
    /// <exception cref="ProjectNotFoundException">この利用者のプロジェクト保存先に指定したプロジェクトがない場合。</exception>
    /// <exception cref="TimeRecordAlreadyRecordingException">指定したプロジェクトに記録中の作業記録がある場合。</exception>
    public StartTimeRecordResult Start(string? projectId = null)
    {
        var startedAt = timeProvider.GetUtcNow();
        var timeRecord =
            projectId is null
                ? TimeRecord.Start(startedAt)
                : Start(startedAt, projectId);
        repository.Add(timeRecord);
        return TimeRecordResultMapper.ToStartResult(timeRecord);
    }

    /// <summary>指定した利用者のプロジェクトで記録を開始できる場合に、保存前の新しい作業記録を返します。</summary>
    /// <param name="startedAt">開始要求時の時刻。</param>
    /// <param name="projectId">記録先の利用者プロジェクト識別子。</param>
    /// <returns>記録先プロジェクトに属する新しい作業記録。</returns>
    /// <exception cref="ProjectNotFoundException">この利用者のプロジェクト保存先に指定したプロジェクトがない場合。</exception>
    /// <exception cref="TimeRecordAlreadyRecordingException">指定したプロジェクトに記録中の作業記録がある場合。</exception>
    TimeRecord Start(DateTimeOffset startedAt, string projectId)
    {
        var project = FindProject(projectId);

        if (repository.All.Any(record => record.IsRecording && record.Project?.Id == projectId))
            throw new TimeRecordAlreadyRecordingException();

        return TimeRecord.Start(startedAt, project);
    }

    /// <summary>利用者本人が登録したプロジェクトを識別子で探します。</summary>
    /// <param name="projectId">探すプロジェクトの識別子。</param>
    /// <returns>一致した利用者のプロジェクト。</returns>
    /// <exception cref="ProjectNotFoundException">この利用者のプロジェクト保存先に一致するプロジェクトがない場合。</exception>
    Project FindProject(string? projectId) =>
        projects.All.SingleOrDefault(project => project.Id == projectId)
            ?? throw new ProjectNotFoundException();

    /// <summary>利用者が所有する記録を終了します。</summary>
    /// <param name="id">終了する記録の識別子。</param>
    /// <returns>終了した作業記録。</returns>
    /// <exception cref="TimeRecordNotFoundException">この利用者の保存先に指定した記録がない場合。</exception>
    /// <exception cref="TimeRecordAlreadyEndedException">指定した記録が終了済みの場合。</exception>
    public EndTimeRecordResult End(Guid id)
    {
        var endedAt = timeProvider.GetUtcNow();
        try
        {
            var endedRecord = repository.Update(id, record => record.End(endedAt));
            return TimeRecordResultMapper.ToEndResult(endedRecord, endedAt);
        }
        catch (Kizamu.Domain.TimeRecordAlreadyEndedException)
        {
            throw new TimeRecordAlreadyEndedException();
        }
    }

    /// <summary>利用者が所有する未指定の完了記録を、識別子と開始・終了時刻を保ったまま利用者の登録プロジェクトに割り当てて保存します。</summary>
    /// <param name="id">所属を割り当てる記録の識別子。</param>
    /// <param name="projectId">割り当て先となる利用者の登録プロジェクトの識別子。nullは所属の解除の指定に使いますが、解除はまだ実装していません。</param>
    /// <exception cref="ProjectNotFoundException">この利用者のプロジェクト保存先に指定したプロジェクトがない場合。記録は変更されません。</exception>
    public void AssignProject(Guid id, string? projectId)
    {
        var project = FindProject(projectId);
        repository.Update(id, record => record.AssignProject(project));
    }

    /// <summary>取得時点で利用者が所有する記録を保存順に取得します。</summary>
    /// <returns>利用者の記録一覧。記録がなければ空です。記録中の終了時刻はnullです。</returns>
    public GetTimeRecordResult[] GetRecords() =>
        [.. from record in repository.All
            select TimeRecordResultMapper.ToGetResult(record)];
}
