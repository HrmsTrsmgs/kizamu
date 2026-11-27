using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>記録操作の対象を認証済みの利用者に限定します。</summary>
/// <param name="timeProvider">記録の開始・終了時刻の取得元。</param>
/// <param name="repositoryProvider">利用者ごとの記録の保存先。</param>
public sealed class TimeRecordOperationsFactory(
    TimeProvider timeProvider,
    IUserTimeRecordRepositoryProvider repositoryProvider)
{
    /// <summary>本人の記録を操作します。保存先は初めて記録を開始した時点で作成します。</summary>
    /// <param name="user">認証済みの利用者。</param>
    /// <returns>指定した利用者の作業記録の操作。</returns>
    public TimeRecordOperations For(User user) => new(user, timeProvider, repositoryProvider);
}
