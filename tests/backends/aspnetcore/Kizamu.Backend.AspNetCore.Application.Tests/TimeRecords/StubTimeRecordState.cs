using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

/// <summary>検索結果を設定し、保存要求を記録します。保存先自体の振る舞いは実装しません。</summary>
sealed class StubTimeRecordState : ITimeRecordState
{
    public Func<Guid, TimeRecord?> FindRecord { get; set; } = _ => null;
    public List<TimeRecord> Added { get; } = [];
    public List<TimeRecord> Updated { get; } = [];

    public TimeRecord? Current => throw new NotSupportedException();
    public IReadOnlyList<TimeRecord> All => throw new NotSupportedException();
    public TimeRecord[] CopyAll() => throw new NotSupportedException();
    public TimeRecord? Find(Guid id) => FindRecord(id);
    public void Update(TimeRecord timeRecord) => Updated.Add(timeRecord);
    public void Add(TimeRecord timeRecord) => Added.Add(timeRecord);
}
