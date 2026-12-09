using Kizamu.Domain;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>Domainの作業記録から、操作ごとに必要な識別子、時刻、所属情報を公開する結果を組み立てます。</summary>
[Mapper]
static partial class TimeRecordResultMapper
{
    /// <summary>開始した記録の識別子、開始時刻と指定済みのプロジェクトIDを取得します。</summary>
    /// <param name="record">開始操作で生成し、保存した作業記録。</param>
    /// <returns>開始した記録の識別子、開始時刻と所属識別子。</returns>
    internal static StartTimeRecordResult ToStartResult(TimeRecord record) =>
        new(record.Id, record.StartedAt, record.Project?.Id);

    /// <summary>終了操作で確定した終了時刻を結果に含めます。</summary>
    /// <param name="record">識別子と開始時刻を保持する終了済みの作業記録。</param>
    /// <param name="endedAt">今回の終了操作で確定した時刻。</param>
    /// <returns>終了した記録の識別子、開始時刻、確定した終了時刻。</returns>
    [MapperIgnoreSource(nameof(TimeRecord.EndedAt))]
    [MapperIgnoreSource(nameof(TimeRecord.IsRecording))]
    [MapperIgnoreSource(nameof(TimeRecord.Project))]
    internal static partial EndTimeRecordResult ToEndResult(TimeRecord record, DateTimeOffset endedAt);

    /// <summary>一覧用の結果として記録の識別子、時刻と指定済みのプロジェクトIDを取得します。</summary>
    /// <param name="record">利用者の保存先から取得した作業記録。</param>
    /// <returns>識別子、開始・終了時刻と所属識別子を含む一覧の一要素。</returns>
    [MapperIgnoreSource(nameof(TimeRecord.IsRecording))]
    internal static partial GetTimeRecordResult ToGetResult(TimeRecord record);
}
