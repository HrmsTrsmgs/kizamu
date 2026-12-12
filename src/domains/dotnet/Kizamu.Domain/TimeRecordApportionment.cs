namespace Kizamu.Domain;

/// <summary>作業記録と按分後の計上時間を表します。</summary>
/// <param name="Record">元の作業記録。</param>
/// <param name="Duration">按分後の計上時間。</param>
public sealed record TimeRecordApportionmentResult(TimeRecord Record, TimeSpan Duration);

/// <summary>按分で、ある時間帯に記録が受け持つ割合を表します。</summary>
/// <param name="StartedAt">時間帯の開始時刻。</param>
/// <param name="EndedAt">時間帯の終了時刻。</param>
/// <param name="Ratio">時間帯に並行して進行した記録数の逆数。単独なら1、二件が並行なら0.5。</param>
/// <remarks>実装前のテストをコンパイルするための仮宣言です。型の名前と形は未確定です。</remarks>
public sealed record TimeRecordApportionmentShare(DateTimeOffset StartedAt, DateTimeOffset EndedAt, double Ratio);

/// <summary>作業記録の重複時間を按分します。</summary>
public static class TimeRecordApportionment
{
    /// <summary>同時に進行した時間はその時点の記録数で均等に按分し、単独の時間はその記録に計上します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定した作業記録。</param>
    /// <returns>元の記録と按分後の計上時間。</returns>
    public static IReadOnlyList<TimeRecordApportionmentResult> Calculate(IReadOnlyList<TimeRecord> records)
    {
        DateTimeOffset[] boundaries =
            [
                .. (
                        from record in records
                        from time in new[] { record.StartedAt, record.EndedAt!.Value }
                        select time
                    )
                    .Distinct()
                    .Order()
            ];
        var shares =
            from interval in boundaries.Zip(boundaries.Skip(1), (start, end) => (Start: start, End: end))
            from share in CalculateIntervalShares(records, interval.Start, interval.End)
            select share;

        return
        [
            .. from entry in records.Index()
               join share in shares on entry.Index equals share.RecordIndex into recordShares
               select new TimeRecordApportionmentResult(
                   entry.Item,
                   recordShares.Aggregate(TimeSpan.Zero, (total, share) => total + share.Duration))
        ];
    }

    /// <summary>区間の時間を、その区間全体で進行している記録に均等配分します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定した作業記録。</param>
    /// <param name="intervalStart">配分する区間の開始時刻。</param>
    /// <param name="intervalEnd">配分する区間の終了時刻。</param>
    /// <returns>進行している記録の入力位置と、その記録への配分時間。進行している記録がない区間では空です。</returns>
    /// <remarks>区間の内側には、どの記録の開始時刻も終了時刻も含まないことが前提です。</remarks>
    static IEnumerable<(int RecordIndex, TimeSpan Duration)> CalculateIntervalShares(
        IReadOnlyList<TimeRecord> records,
        DateTimeOffset intervalStart,
        DateTimeOffset intervalEnd)
    {
        int[] activeRecordIndexes =
            [
                .. from entry in records.Index()
                   where entry.Item.StartedAt <= intervalStart && entry.Item.EndedAt!.Value >= intervalEnd
                   select entry.Index
            ];

        return
            from index in activeRecordIndexes
            select (index, (intervalEnd - intervalStart) / activeRecordIndexes.Length);
    }

    /// <summary>指定した記録が受け持つ割合を、並行数が変わる時間帯ごとに時系列で取得します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定した作業記録。</param>
    /// <param name="record">割合を取得する、<paramref name="records"/> に含まれる記録。</param>
    /// <returns>時間帯ごとの割合を開始時刻の順に並べたもの。</returns>
    /// <remarks>実装前のテストをコンパイルするための仮宣言です。メソッドの名前・引数・戻り値の型を含む公開APIの形は未確定です。</remarks>
    /// <exception cref="NotImplementedException">時間帯ごとの割合を実装するまでは常にスローされます。</exception>
    public static IReadOnlyList<TimeRecordApportionmentShare> CalculateShares(
        IReadOnlyList<TimeRecord> records,
        TimeRecord record) =>
        throw new NotImplementedException();

    /// <summary>重複時間のうち指定した時間帯内で参加記録IDの組が一致する区間だけに指定の口数比を適用します。その他の重複時間は均等に按分し、単独の時間は全てその記録に計上します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定した作業記録。</param>
    /// <param name="apportionments">時間帯と参加記録IDごとの口数による配分指定。</param>
    /// <returns>元の記録と按分後の計上時間。</returns>
    /// <remarks>MVP後の配分指定を検証するSkipテスト用の仮宣言です。既存の均等按分APIは引き続き利用できます。</remarks>
    /// <exception cref="NotImplementedException">配分指定の計算を実装するまでは常にスローされます。</exception>
    public static IReadOnlyList<TimeRecordApportionmentResult> Calculate(
        IEnumerable<TimeRecord> records,
        IEnumerable<OverlapApportionment> apportionments) =>
        throw new NotImplementedException();
}
