using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>記録サービスの一覧応答を準備し、画面からの一覧取得や終了の要求を検査します。</summary>
static class TimeRecordGatewayMocks
{
    /// <summary>実際の通信を行わず、指定された作業記録一覧を返すモックを作ります。</summary>
    public static Mock<ITimeRecordGateway> 一覧を返す記録サービスを用意する(ImmutableArray<TimeRecord> records)
    {
        var service = new Mock<ITimeRecordGateway>();
        一覧の応答を設定する(service, records);
        return service;
    }

    /// <summary>既存の記録サービスが一覧要求に返す作業記録を設定します。</summary>
    public static void 一覧の応答を設定する(Mock<ITimeRecordGateway> service, ImmutableArray<TimeRecord> records) =>
        service.Setup(it => it.GetTimeRecordsAsync()).ReturnsAsync(records);

    /// <summary>一覧取得の応答を後から完了できるよう指定したタスクを返します。</summary>
    public static void 一覧の応答を設定する(Mock<ITimeRecordGateway> service, Task<ImmutableArray<TimeRecord>> response) =>
        service.Setup(it => it.GetTimeRecordsAsync()).Returns(response);

    /// <summary>一覧応答を保留し、呼び出し側から成否を返せるようにします。</summary>
    public static TaskCompletionSource<ImmutableArray<TimeRecord>> Arrange一覧応答の保留(Mock<ITimeRecordGateway> service)
    {
        var response = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        一覧の応答を設定する(service, response.Task);
        return response;
    }

    /// <summary>一覧取得に指定した例外を返すようにします。</summary>
    public static void 一覧の応答を失敗させる(Mock<ITimeRecordGateway> service, Exception error) =>
        service.Setup(it => it.GetTimeRecordsAsync()).ThrowsAsync(error);

    /// <summary>画面から記録サービスへ送られた操作要求の回数を確認します。</summary>
    extension(Mock<ITimeRecordGateway> self)
    {
        /// <summary>記録一覧の取得要求が期待回数行われたことを検証します。</summary>
        public void ShouldHaveReceivedListRequest(Times times) =>
            self.Verify(it => it.GetTimeRecordsAsync(), times);

        /// <summary>いずれかの記録への終了要求が期待回数行われたことを検証します。</summary>
        public void ShouldHaveReceivedAnyEndRequest(Times times) =>
            self.Verify(it => it.EndTimeRecordAsync(It.IsAny<TimeRecord>()), times);
    }
}
