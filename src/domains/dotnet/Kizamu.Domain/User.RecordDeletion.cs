namespace Kizamu.Domain;

// Userの削除と復元の操作を定義する部分です。型の説明は User.cs にあります。
public sealed partial record User
{
    /// <summary>本人が直近に削除した作業記録を保持します。次の削除で置き換えられ、元に戻すと null に戻ります。未削除の場合も null です。</summary>
    TimeRecord? lastDeletedRecord;

    /// <summary>本人の作業記録を一覧から削除します。</summary>
    /// <param name="record">削除する本人の作業記録。記録中の記録も指定できます。</param>
    /// <remarks>本人の一覧にない記録を指定すると <see cref="RecordNotOwnedException"/> を送出し、本人の一覧は変えません。削除した記録は直近の一件として保持し、以前の一件は置き換えます。</remarks>
    /// <exception cref="RecordNotOwnedException">記録が本人の一覧にありません。</exception>
    public void DeleteRecord(TimeRecord record)
    {
        records.RemoveAt(IndexOfOwnRecord(record));
        lastDeletedRecord = record;
    }

    /// <summary>直近に削除した本人の作業記録を、削除前の識別子・時刻・所属を保って本人の一覧に戻します。</summary>
    /// <param name="record">元に戻す、直近に削除した本人の作業記録。値をそのまま一覧に加えます。</param>
    /// <remarks>指定された記録が直近に削除した一件でない場合は <see cref="RecordNotRestorableException"/> を送出します。同じプロジェクトの記録と時間が重なる場合は <see cref="RecordOverlapException"/> を送出します。終了していない記録は以後も続くものとして扱い、一方の終了と他方の開始が同じ時刻なら重なりとみなしません。プロジェクト未指定の記録は、重なりを理由に拒否しません。拒否した場合は本人の一覧と直近の削除記録を変えません。元に戻した記録は直近の一件から外れるため、もう一度戻すことはできません。</remarks>
    /// <exception cref="RecordNotRestorableException">記録が直近に削除した一件ではありません。</exception>
    /// <exception cref="RecordOverlapException">同じプロジェクトの記録と時間が重なる場合。</exception>
    public void RestoreRecord(TimeRecord record)
    {
        if (record != lastDeletedRecord)
            throw new RecordNotRestorableException();
        if (record.Project is not null && records.Any(
            other => other.Project == record.Project && record.OverlapsInTime(other)))
            throw new RecordOverlapException();

        records.Add(record);
        lastDeletedRecord = null;
    }
}
