namespace Kizamu.Domain;

/// <summary>利用者が本人の作業記録を削除する操作を持つ部分です。</summary>
public sealed partial record User
{
    /// <summary>本人の作業記録を一覧から削除します。</summary>
    /// <param name="record">削除する本人の作業記録。記録中の記録も指定できます。</param>
    /// <remarks>本人の一覧にない記録を指定した場合の扱いは、他人の記録の拒否を扱う後続の変更で定めます。</remarks>
    public void DeleteRecord(TimeRecord record) => records.Remove(record);
}
