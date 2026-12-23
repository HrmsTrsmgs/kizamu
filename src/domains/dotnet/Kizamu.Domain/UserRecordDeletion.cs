namespace Kizamu.Domain;

// Userの削除と復元の操作を定義する部分です。型の説明は User.cs にあります。
public sealed partial record User
{
    /// <summary>本人の作業記録を一覧から削除します。</summary>
    /// <param name="record">削除する本人の作業記録。記録中の記録も指定できます。</param>
    /// <remarks>本人の一覧にない記録を指定すると <see cref="RecordNotOwnedException"/> を送出し、本人の一覧は変えません。</remarks>
    /// <exception cref="RecordNotOwnedException">記録が本人の一覧にありません。</exception>
    public void DeleteRecord(TimeRecord record)
    {
        records.RemoveAt(IndexOfOwnRecord(record));
    }

    /// <summary>削除した本人の作業記録を、削除前の識別子・時刻・所属を保って本人の一覧に戻します。</summary>
    /// <param name="record">元に戻す、削除した本人の作業記録。値をそのまま一覧に加えます。</param>
    /// <remarks>現時点では所有や重なりを検査せず、指定された記録を一覧に加えます。</remarks>
    public void RestoreRecord(TimeRecord record)
    {
        records.Add(record);
    }
}
