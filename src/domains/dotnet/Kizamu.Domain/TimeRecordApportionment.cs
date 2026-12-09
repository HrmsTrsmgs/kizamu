namespace Kizamu.Domain;

/// <summary>作業記録と按分後の計上時間を表します。</summary>
/// <param name="Record">元の作業記録。</param>
/// <param name="Duration">按分後の計上時間。</param>
public sealed record TimeRecordApportionmentResult(TimeRecord Record, TimeSpan Duration);

/// <summary>作業記録の重複時間を按分します。</summary>
public static class TimeRecordApportionment
{
    /// <summary>作業記録の開始時刻と終了時刻で区間を分け、同時に進行する記録間で均等に按分します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定した作業記録。</param>
    /// <returns>元の記録と按分後の計上時間。</returns>
    public static IReadOnlyList<TimeRecordApportionmentResult> Calculate(IReadOnlyList<TimeRecord> records)
    {
        var boundaries = records
            .SelectMany(record => new[] { record.StartedAt, record.EndedAt!.Value })
            .Distinct()
            .OrderBy(it => it)
            .ToArray();
        var durations = new TimeSpan[records.Count];

        for (var boundaryIndex = 0; boundaryIndex < boundaries.Length - 1; boundaryIndex++)
        {
            var intervalStart = boundaries[boundaryIndex];
            var intervalEnd = boundaries[boundaryIndex + 1];
            var activeRecordIndexes = Enumerable
                .Range(0, records.Count)
                .Where(index =>
                    records[index].StartedAt <= intervalStart
                    && records[index].EndedAt!.Value >= intervalEnd)
                .ToArray();

            if (activeRecordIndexes.Length == 0)
            {
                continue;
            }

            var eachRecordShare = (intervalEnd - intervalStart) / activeRecordIndexes.Length;

            foreach (var index in activeRecordIndexes)
            {
                durations[index] += eachRecordShare;
            }
        }

        return
        [
            .. records.Select((record, index) => new TimeRecordApportionmentResult(record, durations[index]))
        ];
    }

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
