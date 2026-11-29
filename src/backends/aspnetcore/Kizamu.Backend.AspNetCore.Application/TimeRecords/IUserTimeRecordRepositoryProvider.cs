using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>利用者ごとに独立した作業記録の保存先を提供します。</summary>
public interface IUserTimeRecordRepositoryProvider
{
    /// <summary>利用者本人の作業記録の保存先を取得します。</summary>
    /// <param name="user">認証済みの利用者。</param>
    /// <returns>指定した利用者の保存先。記録がない場合も取得できます。</returns>
    ITimeRecordRepository For(User user);
}
