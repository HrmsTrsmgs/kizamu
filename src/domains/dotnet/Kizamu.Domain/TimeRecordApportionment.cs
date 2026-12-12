namespace Kizamu.Domain;

/// <summary>作業記録と、その記録が進行していた時間帯ごとの並行数を表します。</summary>
/// <param name="Record">元の作業記録。</param>
/// <param name="Periods">記録が進行していた時間帯ごとの並行数。開始時刻の順に並び、按分の内訳を表します。</param>
public sealed record TimeRecordApportionmentResult(TimeRecord Record, IReadOnlyList<TimeRecordApportionmentPeriod> Periods)
{
    /// <summary>按分後の計上時間を、各時間帯の長さをその時間帯の並行数で割った時間の合計として取得します。</summary>
    /// <remarks>MVP後の口数による配分指定が入ると、同じ時間帯でも計上時間は指定に応じて変わります。その場合はこの導出を指定に応じた計算へ置き換えます。</remarks>
    public TimeSpan Duration =>
        Periods.Aggregate(TimeSpan.Zero, (total, period) => total + (period.EndedAt - period.StartedAt) / period.ConcurrentCount);
}

/// <summary>按分で、記録が進行していた一つの時間帯と、その間に並行して進行した記録の数を表します。</summary>
/// <param name="StartedAt">時間帯の開始時刻。</param>
/// <param name="EndedAt">時間帯の終了時刻。</param>
/// <param name="ConcurrentCount">時間帯に並行して進行した記録の数。その記録自身を含み、単独なら1、二件が並行なら2。</param>
/// <remarks>時間帯は記録の開始・終了時刻で区切ります。同じ並行数が隣り合う時間帯をまとめるかは未確定です（ai-notes の C006）。</remarks>
public sealed record TimeRecordApportionmentPeriod(DateTimeOffset StartedAt, DateTimeOffset EndedAt, int ConcurrentCount);

/// <summary>作業記録の重複時間を按分します。</summary>
public static class TimeRecordApportionment
{
    /// <summary>同時に進行した時間はその時点の記録数で均等に按分し、単独の時間はその記録に計上します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定した作業記録。</param>
    /// <returns>元の記録と、その記録が進行していた時間帯ごとの並行数。按分後の計上時間は各結果の <see cref="TimeRecordApportionmentResult.Duration"/> で求めます。</returns>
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
        ActiveInterval[] intervals =
            [
                .. from interval in boundaries.Zip(boundaries.Skip(1), (start, end) => (Start: start, End: end))
                   select new ActiveInterval(
                       interval.Start,
                       interval.End,
                       CalculateActiveRecordIndexes(records, interval.Start, interval.End))
            ];

        return
        [
            .. from entry in records.Index()
               select new TimeRecordApportionmentResult(entry.Item, CalculatePeriods(intervals, entry.Index))
        ];
    }

    /// <summary>境界で区切った一つの時間帯と、その時間帯の全体で進行している記録の入力位置です。</summary>
    /// <param name="StartedAt">時間帯の開始時刻。</param>
    /// <param name="EndedAt">時間帯の終了時刻。</param>
    /// <param name="ActiveRecordIndexes">時間帯の全体で進行している記録の入力位置。進行している記録がない時間帯では空です。</param>
    sealed record ActiveInterval(DateTimeOffset StartedAt, DateTimeOffset EndedAt, int[] ActiveRecordIndexes);

    /// <summary>区間の全体で進行している記録の入力位置を取得します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定した作業記録。</param>
    /// <param name="intervalStart">判定する区間の開始時刻。</param>
    /// <param name="intervalEnd">判定する区間の終了時刻。</param>
    /// <returns>区間の全体で進行している記録の入力位置。進行している記録がない区間では空です。</returns>
    /// <remarks>区間の内側には、どの記録の開始時刻も終了時刻も含まないことが前提です。</remarks>
    static int[] CalculateActiveRecordIndexes(
        IReadOnlyList<TimeRecord> records,
        DateTimeOffset intervalStart,
        DateTimeOffset intervalEnd) =>
        [
            .. from entry in records.Index()
               where entry.Item.StartedAt <= intervalStart && entry.Item.EndedAt!.Value >= intervalEnd
               select entry.Index
        ];

    /// <summary>指定した記録が進行していた時間帯を、時間帯ごとの並行数とともに時系列で取得します。</summary>
    /// <param name="intervals">records の境界で区切った時間帯と、その全体で進行している記録の入力位置。</param>
    /// <param name="recordIndex">時間帯を取得する記録の入力位置。</param>
    /// <returns>記録が進行していた時間帯を開始時刻の順に並べたもの。進行していない時間帯は含みません。</returns>
    static IReadOnlyList<TimeRecordApportionmentPeriod> CalculatePeriods(ActiveInterval[] intervals, int recordIndex) =>
        [
            .. from interval in intervals
               where interval.ActiveRecordIndexes.Contains(recordIndex)
               select new TimeRecordApportionmentPeriod(
                   interval.StartedAt,
                   interval.EndedAt,
                   interval.ActiveRecordIndexes.Length)
        ];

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
