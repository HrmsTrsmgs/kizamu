using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>画面に表示する作業記録の一覧を管理します。</summary>
internal sealed class TimeRecordListViewModel
{
    List<TimeRecord> records = [];

    /// <summary>サーバーの応答順を保ち、取得中に確定した操作を反映した一覧を取得します。</summary>
    public IReadOnlyList<TimeRecord> Records => records;

    /// <summary>取得した一覧へ、取得中に確定した操作結果を反映します。</summary>
    /// <param name="loadedRecords">サーバーから応答順で取得した一覧。</param>
    /// <param name="updatesDuringLoad">一覧の応答を待つ間に確定した操作結果を、確定した順に並べたもの。</param>
    public void ApplyLoadedRecords(IReadOnlyList<TimeRecord> loadedRecords, IReadOnlyList<TimeRecord> updatesDuringLoad) =>
        records = MergeLoadedRecords(loadedRecords, updatesDuringLoad);

    /// <summary>確定した開始記録を一覧の末尾へ追加します。</summary>
    public void ApplyStartedRecord(TimeRecord record) => records.Add(record);

    /// <summary>一覧にある同じ識別子の記録を、確定した終了記録で置き換えます。</summary>
    /// <param name="record">終了操作の応答で確定した記録。対応する識別子の記録が一覧にあることを前提とします。</param>
    public void ApplyEndedRecord(TimeRecord record) =>
        records[records.FindIndex(it => it.Id == record.Id)] = record;

    /// <summary>応答の順序を保って同じIDを最新の操作結果に置き換え、応答にないIDは最初に操作した順に加えます。</summary>
    static List<TimeRecord> MergeLoadedRecords(IReadOnlyList<TimeRecord> loadedRecords, IReadOnlyList<TimeRecord> updatesDuringLoad)
    {
        var latestUpdates =
            (from update in updatesDuringLoad
             group update by update.Id into updates
             select updates.Last()).ToArray();
        var latestUpdatesById = latestUpdates.ToDictionary(it => it.Id);

        var recordsFromResponse =
            from record in loadedRecords
            select latestUpdatesById.GetValueOrDefault(record.Id, record);

        var recordsMissingFromResponse =
            from update in latestUpdates
            where !loadedRecords.Any(record => record.Id == update.Id)
            select update;

        return [.. recordsFromResponse, .. recordsMissingFromResponse];
    }
}
