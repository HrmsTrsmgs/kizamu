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
    public TimeRecord? Current
    {
        get
        {
            lock (sync)
                return timeRecords.LastOrDefault();
        }
    }

    /// <inheritdoc />
    public TimeRecord? Find(Guid id)
    {
        lock (sync)
        {
            var index = FindIndex(id);
            return index < 0 ? null : timeRecords[index];
        }
    }

    /// <inheritdoc />
    public void Update(TimeRecord timeRecord)
    {
        lock (sync)
        {
            var index = FindIndex(timeRecord.Id);
            if (index < 0)
                throw new TimeRecordNotFoundException();

            timeRecords[index] = timeRecord;
        }
    }

    /// <summary>呼び出し元がロックを保持している間に、指定IDの記録の位置を取得します。</summary>
    int FindIndex(Guid id) => timeRecords.FindIndex(it => it.Id == id);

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

    /// <inheritdoc />
    public IReadOnlyList<TimeRecord> All => timeRecords;
}
