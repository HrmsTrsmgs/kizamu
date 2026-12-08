namespace Kizamu.Domain;

/// <summary>作業記録と按分後の計上時間を表します。</summary>
/// <param name="Record">元の作業記録。</param>
/// <param name="Duration">按分後の計上時間。</param>
public sealed record TimeRecordApportionmentResult(TimeRecord Record, TimeSpan Duration);

/// <summary>作業記録の重複時間を按分します。</summary>
public static class TimeRecordApportionment
{
    /// <summary>二つの作業記録に重複時間がある場合、その時間を均等に按分します。</summary>
    /// <param name="records">開始時刻と終了時刻が確定し、重複する二つの作業記録。</param>
    /// <returns>元の記録と按分後の計上時間。</returns>
    public static IReadOnlyList<TimeRecordApportionmentResult> Calculate(IReadOnlyList<TimeRecord> records)
    {
        var first = records[0];
        var second = records[1];
        var overlapStart = first.StartedAt > second.StartedAt ? first.StartedAt : second.StartedAt;
        var overlapEnd = first.EndedAt!.Value < second.EndedAt!.Value ? first.EndedAt.Value : second.EndedAt.Value;
        var overlap = overlapEnd - overlapStart;
        var eachRecordShare = overlap / 2;

        return
        [
            new(first, first.DurationAt(first.EndedAt.Value) - eachRecordShare),
            new(second, second.DurationAt(second.EndedAt.Value) - eachRecordShare)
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
