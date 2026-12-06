using Kizamu.Domain;
using Riok.Mapperly.Abstractions;

namespace Kizamu.Backend.AspNetCore.Application.TimeRecords;

/// <summary>Domainの作業記録から、現在の識別子と時刻だけを公開する各ユースケースの結果を組み立てます。</summary>
[Mapper]
static partial class TimeRecordResultMapper
{
    /// <summary>開始結果には識別子と開始時刻を含めます。</summary>
    [MapperIgnoreSource(nameof(TimeRecord.EndedAt))]
    [MapperIgnoreSource(nameof(TimeRecord.IsRecording))]
    [MapperIgnoreSource(nameof(TimeRecord.Project))]
    internal static partial StartTimeRecordResult ToStartResult(TimeRecord record);

    /// <summary>終了操作で確定した終了時刻を結果に含めます。</summary>
    [MapperIgnoreSource(nameof(TimeRecord.EndedAt))]
    [MapperIgnoreSource(nameof(TimeRecord.IsRecording))]
    [MapperIgnoreSource(nameof(TimeRecord.Project))]
    internal static partial EndTimeRecordResult ToEndResult(TimeRecord record, DateTimeOffset endedAt);

    /// <summary>一覧用の結果に記録の時刻と、設定済みの場合はプロジェクトIDを写します。</summary>
    internal static GetTimeRecordResult ToGetResult(TimeRecord record) =>
        new(record.Id, record.StartedAt, record.EndedAt, record.Project?.Id);
}
