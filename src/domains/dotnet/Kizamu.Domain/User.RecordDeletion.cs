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
    /// <remarks>指定された記録が直近に削除した一件でない場合は <see cref="RecordNotRestorableException"/> を送出します。削除した記録がプロジェクトに属し、本人の一覧に同じプロジェクトの記録で削除した記録と時間が重なるものが一件でもある場合は <see cref="RecordOverlapException"/> を送出します。記録は、削除した記録の終了時刻より前に開始し、削除した記録の開始時刻より後に終了する（または終了していない）場合に重なるとみなします。削除した記録が記録中の場合は終了していないものとして扱います。削除した記録の終了時刻に開始する記録と、削除した記録の開始時刻に終了する記録は重なりとみなしません。いずれの場合も本人の一覧と直近の削除記録は変えません。元に戻した記録は直近の一件から外れるため、もう一度戻すことはできません。プロジェクト未指定の記録は、一覧にある記録によらず復元を拒否しません。</remarks>
    /// <exception cref="RecordNotRestorableException">記録が直近に削除した一件ではありません。</exception>
    /// <exception cref="RecordOverlapException">削除した記録がプロジェクトに属し、本人の一覧に削除した記録と時間が重なる同じプロジェクトの記録が一件でもある場合。</exception>
    public void RestoreRecord(TimeRecord record)
    {
        if (record != lastDeletedRecord)
            throw new RecordNotRestorableException();
        if (record.Project is not null && records.Any(other => other.Project == record.Project && (record.EndedAt is null || other.StartedAt < record.EndedAt) && (other.EndedAt is null || other.EndedAt > record.StartedAt)))
            throw new RecordOverlapException();

        records.Add(record);
        lastDeletedRecord = null;
    }
}
