using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>検証済みの利用者が所有する作業記録を開始・終了・時刻修正・一覧取得します。</summary>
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
        var project =
            projects.All.SingleOrDefault(project => project.Id == projectId)
                ?? throw new ProjectNotFoundException();

        if (repository.All.Any(record => record.IsRecording && record.Project?.Id == projectId))
            throw new TimeRecordAlreadyRecordingException();

        return TimeRecord.Start(startedAt, project);
    }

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

    /// <summary>本人の保存済みの完了記録の識別子と所属を保ち、開始時刻と終了時刻を修正します。</summary>
    /// <param name="id">修正する記録の識別子。</param>
    /// <param name="startedAt">修正後の開始時刻。</param>
    /// <param name="endedAt">修正後の終了時刻。</param>
    /// <exception cref="TimeRecordNotFoundException">この利用者の保存先に指定した記録がない場合。</exception>
    /// <exception cref="TimeRecordOverlapException">同じプロジェクトまたは双方が所属なしの別の記録について、修正後の終了時刻がその開始時刻より後で、かつ、その記録が進行中か、修正後の開始時刻がその終了時刻より前の場合。終了時刻が開始時刻以前でも先に検査します。</exception>
    /// <exception cref="ArgumentException">上記の重複条件に該当せず、修正後の終了時刻が開始時刻と同じか、それより前の場合。</exception>
    public void CorrectTimes(Guid id, DateTimeOffset startedAt, DateTimeOffset endedAt)
    {
        repository.Update(id, record =>
        {
            if (repository.All.Any(existingRecord => existingRecord.Id != record.Id && existingRecord.Project?.Id == record.Project?.Id && endedAt > existingRecord.StartedAt && (existingRecord.EndedAt is null || startedAt < existingRecord.EndedAt)))
                throw new TimeRecordOverlapException();

            return record.CorrectTimes(startedAt, endedAt);
        });
    }

    /// <summary>本人の進行中記録の開始時刻を修正し、同じ識別子と所属で記録中のまま保存します。</summary>
    /// <param name="id">修正する記録の識別子。</param>
    /// <param name="startedAt">修正後の開始時刻。</param>
    /// <exception cref="TimeRecordNotFoundException">この利用者の保存先に指定した記録がない場合。</exception>
    /// <exception cref="Kizamu.Domain.TimeRecordAlreadyEndedException">指定した記録が終了済みの場合。</exception>
    /// <remarks>現在は所属を問わず、終了時刻が修正後の開始時刻より後の完了記録がある場合に修正を拒否します。所属による重複判定は未実装です。</remarks>
    /// <exception cref="TimeRecordOverlapException">現在は所属を問わず、終了時刻が修正後の開始時刻より後の完了記録がある場合。</exception>
    public void CorrectStartTime(Guid id, DateTimeOffset startedAt) =>
        repository.Update(id, record =>
        {
            var corrected = record.CorrectStartTime(startedAt);
            // TODO: 別所属の完了記録と重複する修正を許可する処理は未対応。
            if (repository.All.Any(existingRecord => existingRecord.EndedAt > startedAt))
                throw new TimeRecordOverlapException();

            return corrected;
        });

    /// <summary>取得時点で利用者が所有する記録を保存順に取得します。</summary>
    /// <returns>利用者の記録一覧。記録がなければ空です。記録中の終了時刻はnullです。</returns>
    public GetTimeRecordResult[] GetRecords() =>
        [.. from record in repository.All
            select TimeRecordResultMapper.ToGetResult(record)];
}
