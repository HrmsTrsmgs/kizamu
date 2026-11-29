using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>データベースに作業記録を保持します。未実装です。</summary>
public sealed class DatabaseTimeRecordRepository : ITimeRecordRepository
{
    /// <summary>保存先を指定します。</summary>
    /// <param name="connectionString">保存先の接続情報。</param>
    public DatabaseTimeRecordRepository(string connectionString) => throw new NotImplementedException();

    /// <summary>作業記録を追加します。</summary>
    /// <param name="timeRecord">追加する記録。</param>
    public void Add(TimeRecord timeRecord) => throw new NotImplementedException();

    /// <inheritdoc />
    public TimeRecord[] CopyAll() => throw new NotImplementedException();

    /// <inheritdoc />
    public TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update) => throw new NotImplementedException();
}
