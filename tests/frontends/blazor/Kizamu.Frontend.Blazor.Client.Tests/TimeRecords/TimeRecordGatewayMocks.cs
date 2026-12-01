using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

static class TimeRecordGatewayMocks
{
    public static Mock<ITimeRecordGateway> 一覧を返す記録サービスを用意する(ImmutableArray<TimeRecord> records)
    {
        var service = new Mock<ITimeRecordGateway>();
        一覧の応答を設定する(service, records);
        return service;
    }

    public static void 一覧の応答を設定する(Mock<ITimeRecordGateway> service, ImmutableArray<TimeRecord> records) =>
        service.Setup(it => it.GetTimeRecordsAsync()).ReturnsAsync(records);

    extension(Mock<ITimeRecordGateway> self)
    {
        /// <summary>記録一覧の取得要求が期待回数行われたことを検証します。</summary>
        public void ShouldHaveReceivedListRequest(Times times) =>
            self.Verify(it => it.GetTimeRecordsAsync(), times);
    }
}
