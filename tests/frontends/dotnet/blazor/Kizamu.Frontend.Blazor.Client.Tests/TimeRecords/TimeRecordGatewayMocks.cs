using System.Collections.Immutable;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

/// <summary>記録サービスの一覧応答を準備し、画面からの一覧取得や終了、削除、復元の要求を検査します。</summary>
static class TimeRecordGatewayMocks
{
    /// <summary>実際の通信を行わず、指定された作業記録一覧を返すテスト用の記録サービスを用意します。</summary>
    /// <param name="records">一覧取得要求に対して返す作業記録群。</param>
    /// <returns>指定された記録を一覧応答として返す記録サービスのモック。</returns>
    public static Mock<ITimeRecordGateway> 一覧を返す記録サービスを用意する(ImmutableArray<TimeRecord> records)
    {
        var service = new Mock<ITimeRecordGateway>();
        一覧の応答を設定する(service, records);
        return service;
    }

    /// <summary>既存の記録サービスが一覧要求に返す作業記録を設定します。</summary>
    /// <param name="service">一覧要求への応答を設定する記録サービスのモック。</param>
    /// <param name="records">一覧取得要求に対して返す作業記録群。</param>
    public static void 一覧の応答を設定する(Mock<ITimeRecordGateway> service, ImmutableArray<TimeRecord> records) =>
        service.Setup(it => it.GetTimeRecordsAsync()).ReturnsAsync(records);

    /// <summary>一覧取得に対し、テストから完了時点を制御できる指定の応答を用意します。</summary>
    /// <param name="service">一覧要求への応答を設定する記録サービスのモック。</param>
    /// <param name="response">記録一覧を取得する要求にそのまま返すタスク。未完了なら一覧応答を保留できます。</param>
    public static void 一覧の応答を設定する(Mock<ITimeRecordGateway> service, Task<ImmutableArray<TimeRecord>> response) =>
        service.Setup(it => it.GetTimeRecordsAsync()).Returns(response);

    /// <summary>一覧応答を保留し、呼び出し側から成否を返せるようにします。</summary>
    /// <param name="service">一覧要求への応答を設定する記録サービスのモック。</param>
    /// <returns>一覧取得に返す応答をテストから成功または失敗で完了できる完了源。</returns>
    public static TaskCompletionSource<ImmutableArray<TimeRecord>> Arrange一覧応答の保留(Mock<ITimeRecordGateway> service)
    {
        var response = new TaskCompletionSource<ImmutableArray<TimeRecord>>();
        一覧の応答を設定する(service, response.Task);
        return response;
    }

    /// <summary>一覧取得に指定した例外を返すようにします。</summary>
    /// <param name="service">一覧要求への応答を設定する記録サービスのモック。</param>
    /// <param name="error">記録一覧の取得が失敗するときに返す例外。</param>
    public static void 一覧の応答を失敗させる(Mock<ITimeRecordGateway> service, Exception error) =>
        service.Setup(it => it.GetTimeRecordsAsync()).ThrowsAsync(error);

    /// <summary>画面から記録サービスへ送られた操作要求の回数を確認します。</summary>
    /// <param name="self">一覧取得や記録終了の呼び出し履歴を検査する記録サービスのモック。</param>
    extension(Mock<ITimeRecordGateway> self)
    {
        /// <summary>記録一覧の取得要求が期待回数行われたことを検証します。</summary>
        /// <param name="times">記録一覧の取得が要求される回数。</param>
        public void ShouldHaveReceivedListRequest(Times times) =>
            self.Verify(it => it.GetTimeRecordsAsync(), times);

        /// <summary>いずれかの記録への終了要求が期待回数行われたことを検証します。</summary>
        /// <param name="times">いずれかの記録の終了が要求される回数。</param>
        public void ShouldHaveReceivedAnyEndRequest(Times times) =>
            self.Verify(it => it.EndTimeRecordAsync(It.IsAny<TimeRecord>()), times);

        /// <summary>いずれかの記録の削除要求が期待回数行われたことを検証します。</summary>
        /// <param name="times">いずれかの記録の削除が要求される回数。</param>
        public void ShouldHaveReceivedAnyDeleteRequest(Times times) =>
            self.Verify(it => it.DeleteTimeRecordAsync(It.IsAny<TimeRecord>()), times);

        /// <summary>指定した記録の削除要求が期待回数行われたことを検証します。</summary>
        /// <param name="record">削除を要求される記録。</param>
        /// <param name="times">指定した記録の削除が要求される回数。</param>
        public void ShouldHaveReceivedDeleteRequest(TimeRecord record, Times times) =>
            self.Verify(it => it.DeleteTimeRecordAsync(record), times);

        /// <summary>指定した記録の復元要求が期待回数行われたことを検証します。</summary>
        /// <param name="record">復元を要求される記録。</param>
        /// <param name="times">指定した記録の復元が要求される回数。</param>
        public void ShouldHaveReceivedRestoreRequest(TimeRecord record, Times times) =>
            self.Verify(it => it.RestoreTimeRecordAsync(record), times);
    }
}
