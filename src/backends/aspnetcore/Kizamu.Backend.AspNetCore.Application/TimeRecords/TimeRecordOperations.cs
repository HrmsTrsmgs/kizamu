using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>検証済みの利用者が所有する作業記録を開始・終了・一覧取得します。</summary>
/// <param name="user">記録を操作する認証済みの利用者。</param>
/// <param name="timeProvider">記録の開始・終了時刻の取得元。</param>
/// <param name="store">利用者ごとの記録の保存先。</param>
public sealed class TimeRecordOperations(
    User user,
    TimeProvider timeProvider,
    IUserTimeRecordStore store)
{
    /// <summary>利用者の保存先に新しい記録を追加します。</summary>
    /// <returns>開始した作業記録。</returns>
    public StartTimeRecordResult Start() =>
        new TimeRecordStartOperation(timeProvider, store.GetOrCreate(user)).Execute();

    /// <summary>利用者が所有する記録を終了します。</summary>
    /// <param name="id">終了する記録の識別子。</param>
    /// <returns>終了した作業記録。</returns>
    /// <exception cref="TimeRecordNotFoundException">この利用者の保存先に指定した記録がない場合。</exception>
    public EndTimeRecordResult End(Guid id)
    {
        var state = store.Find(user) ?? throw new TimeRecordNotFoundException();
        return new TimeRecordEndOperation(timeProvider, state).Execute(id);
    }

    /// <summary>列挙開始時点で利用者が所有する記録を保存順に取得します。</summary>
    /// <returns>利用者の記録一覧。保存先がなければ空です。</returns>
    public IEnumerable<GetTimeRecordResult> GetRecords()
    {
        if (store.Find(user) is not { } state)
            yield break;

        foreach (var record in new TimeRecordReader(state).Execute())
            yield return record;
    }
}
