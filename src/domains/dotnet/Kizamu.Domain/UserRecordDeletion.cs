namespace Kizamu.Domain;

// Userの削除操作を定義する部分です。型の説明は User.cs にあります。
public sealed partial record User
{
    /// <summary>本人の作業記録を一覧から削除します。</summary>
    /// <param name="record">削除する本人の作業記録。記録中の記録も指定できます。</param>
    /// <remarks>本人の一覧にない記録を指定すると <see cref="RecordNotOwnedException"/> を送出し、本人の一覧は変えません。</remarks>
    /// <exception cref="RecordNotOwnedException">記録が本人の一覧にありません。</exception>
    public void DeleteRecord(TimeRecord record)
    {
        if (!records.Remove(record))
            throw new RecordNotOwnedException();
    }
}
