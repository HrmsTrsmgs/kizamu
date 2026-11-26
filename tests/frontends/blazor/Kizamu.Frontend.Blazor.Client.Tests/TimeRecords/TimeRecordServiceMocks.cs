using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

static class TimeRecordServiceMocks
{
    public static Mock<ITimeRecordService> 一覧を返す記録サービスを用意する(ImmutableArray<TimeRecord> records)
    {
        var service = new Mock<ITimeRecordService>();
        一覧の応答を設定する(service, records);
        return service;
    }

    public static void 一覧の応答を設定する(Mock<ITimeRecordService> service, ImmutableArray<TimeRecord> records) =>
        service.Setup(it => it.GetTimeRecordsAsync()).ReturnsAsync(records);
}
