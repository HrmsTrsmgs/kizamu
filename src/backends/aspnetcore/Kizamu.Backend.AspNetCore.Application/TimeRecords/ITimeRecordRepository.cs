using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>
/// API呼び出しをまたいで保持する作業記録の状態を表します。
/// </summary>
/// <remarks>取得した記録は保存した識別子と内容を保持します。保存時と同じインスタンスであることは要求しません。</remarks>
public interface ITimeRecordRepository
{
    /// <summary>
    /// 保存した作業記録を列挙します。
    /// </summary>
    /// <remarks>列挙順は未定義です。記録の追加・更新と並行した列挙は保証しません。</remarks>
    IEnumerable<TimeRecord> All { get; }

    /// <summary>
    /// 識別子に一致する作業記録へ、一つの操作として変更を適用して保存します。
    /// </summary>
    /// <param name="id">作業記録の識別子。</param>
    /// <param name="update">保存済み記録から同じ識別子の更新後の記録を生成します。変更が失敗した場合は保存状態を変えません。</param>
    /// <returns>更新後の記録。</returns>
    /// <exception cref="TimeRecordNotFoundException">指定した作業記録が保存先に存在しない場合。</exception>
    TimeRecord Update(Guid id, Func<TimeRecord, TimeRecord> update);

    /// <summary>
    /// 作業記録を追加します。
    /// </summary>
    /// <param name="timeRecord">追加する作業記録。</param>
    void Add(TimeRecord timeRecord);
}
