using System.Collections.Concurrent;
using Kizamu.Backend.AspNetCore.Application;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

/// <summary>記録を開始した利用者ごとに、独立した保存先をメモリに保持します。</summary>
public sealed class InMemoryUserTimeRecordStore : IUserTimeRecordStore
{
    readonly ConcurrentDictionary<User, InMemoryTimeRecordState> states = new();

    /// <inheritdoc />
    public ITimeRecordState GetOrCreate(User user) => states.GetOrAdd(user, static _ => new());

    /// <inheritdoc />
    public ITimeRecordState? Find(User user) => states.GetValueOrDefault(user);
}
