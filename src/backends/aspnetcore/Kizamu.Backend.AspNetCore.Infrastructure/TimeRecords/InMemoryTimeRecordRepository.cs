using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>
/// インスタンスの存続中、作業記録の状態をメモリ上に保持します。
/// </summary>
public sealed class InMemoryTimeRecordRepository : ITimeRecordRepository
{
    readonly List<TimeRecord> timeRecords = [];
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
    public TimeRecord[] CopyAll()
    {
        lock (sync)
            return [.. timeRecords];
    }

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
