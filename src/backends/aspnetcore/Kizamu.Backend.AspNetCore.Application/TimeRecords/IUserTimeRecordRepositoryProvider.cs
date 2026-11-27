using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>利用者ごとに独立した作業記録の保存先を提供します。</summary>
public interface IUserTimeRecordRepositoryProvider
{
    /// <summary>記録を開始する利用者の保存先を取得し、初回だけ作成します。</summary>
    /// <param name="user">認証済みの利用者。</param>
    /// <returns>同じ利用者の並行した開始要求にも共有される保存先。</returns>
    ITimeRecordRepository GetOrCreate(User user);

    /// <summary>利用者の既存の保存先を取得します。</summary>
    /// <param name="user">認証済みの利用者。</param>
    /// <returns>この利用者の保存先。まだ作成されていない場合はnull。</returns>
    ITimeRecordRepository? Find(User user);
}
