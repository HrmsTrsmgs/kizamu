using Kizamu.Domain;
using Kizamu.Backend.AspNetCore.Application.Projects;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>記録操作の対象を認証済みの利用者に限定します。</summary>
/// <param name="timeProvider">記録の開始・終了時刻の取得元。</param>
/// <param name="repositoryProvider">利用者ごとの記録の保存先。</param>
/// <param name="projectRepositoryProvider">利用者ごとのプロジェクトの保存先。</param>
public sealed class TimeRecordOperationsFactory(
    TimeProvider timeProvider,
    IUserTimeRecordRepositoryProvider repositoryProvider,
    IUserProjectRepositoryProvider projectRepositoryProvider)
{
    /// <summary>指定した利用者の作業記録を操作するためのサービスを取得します。</summary>
    /// <param name="user">認証済みの利用者。</param>
    /// <returns>指定した利用者の作業記録の操作。</returns>
    public TimeRecordOperations For(User user) =>
        new(timeProvider, repositoryProvider.For(user), projectRepositoryProvider.For(user));
}
