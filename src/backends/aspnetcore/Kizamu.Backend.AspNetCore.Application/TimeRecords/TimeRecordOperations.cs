using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>検証済みの利用者が所有する作業記録を開始・終了・一覧取得します。</summary>
/// <param name="timeProvider">記録の開始・終了時刻の取得元。</param>
/// <param name="repository">利用者本人の作業記録の保存先。</param>
public sealed class TimeRecordOperations(TimeProvider timeProvider, ITimeRecordRepository repository)
{
    /// <summary>利用者の保存先に新しい記録を追加します。</summary>
    /// <returns>開始した作業記録。</returns>
    public StartTimeRecordResult Start()
    {
        var timeRecord = TimeRecord.Start(timeProvider.GetUtcNow());
        repository.Add(timeRecord);
        return TimeRecordResultMapper.ToStartResult(timeRecord);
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

    /// <summary>取得時点で利用者が所有する記録を保存順に取得します。</summary>
    /// <returns>利用者の記録一覧。記録がなければ空です。記録中の終了時刻はnullです。</returns>
    public GetTimeRecordResult[] GetRecords() =>
        [.. from record in repository.CopyAll()
            select TimeRecordResultMapper.ToGetResult(record)];
}
