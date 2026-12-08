using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>
/// インスタンスの存続中、作業記録の状態をメモリ上に保持します。
/// </summary>
public sealed class InMemoryTimeRecordRepository : ITimeRecordRepository
{
    /// <summary>更新時に指定された記録を置き換えられるよう、読み書きする記録を保持します。</summary>
    readonly List<TimeRecord> timeRecords = [];
    /// <summary>同じリストへの追加と更新が同時に走らないようにします。</summary>
    readonly Lock sync = new();

    /// <inheritdoc />
    public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update)
    {
        lock (sync)
        {
            var index = timeRecords.FindIndex(it => it.Id == id);
            if (index < 0)
                throw new TimeRecordNotFoundException();

            timeRecords[index] = update(timeRecords[index]);
            return timeRecords[index];
        }
    }

    /// <inheritdoc />
    public IEnumerable<TimeRecord> All => timeRecords;

    /// <summary>
    /// 作業記録を追加します。
    /// </summary>
    /// <param name="timeRecord">追加する作業記録。</param>
    public void Add(TimeRecord timeRecord)
    {
        lock (sync)
            timeRecords.Add(timeRecord);
    }
}
