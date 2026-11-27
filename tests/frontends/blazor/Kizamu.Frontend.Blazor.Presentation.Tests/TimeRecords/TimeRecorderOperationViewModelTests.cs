using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

public sealed class TimeRecorderOperationViewModelTests
{
    readonly TimeRecorderOperationViewModel tested = new();

    [Fact]
    public void 初期状態では記録の変更と再取得ができ失敗通知はありません()
    {
        tested.CanOperate.Should().BeTrue();
        tested.CanReload.Should().BeTrue();
        tested.Notice.Should().Be(TimeRecorderViewNotice.None);
    }

    [Fact]
    public void 操作中は記録の変更と再取得ができません()
    {
        tested.BeginOperation();

        tested.IsBusy.Should().BeTrue();
        tested.CanOperate.Should().BeFalse();
        tested.CanReload.Should().BeFalse();
    }

    [Fact]
    public void 最新状態が確認済みなら操作に失敗しても完了後は記録の変更と再取得ができます()
    {
        tested.BeginOperation();
        tested.MarkOperationFailed();

        tested.CompleteOperation();

        tested.IsBusy.Should().BeFalse();
        tested.CanOperate.Should().BeTrue();
        tested.CanReload.Should().BeTrue();
    }

    [Fact]
    public void 操作の失敗は次の操作が完了しても知らせ続けます()
    {
        tested.MarkOperationFailed();
        tested.BeginOperation();

        tested.CompleteOperation();

        tested.HasOperationFailed.Should().BeTrue();
        tested.Notice.Should().Be(TimeRecorderViewNotice.OperationFailed);
    }

    [Fact]
    public void 最新状態が未確認の間は再取得だけができ未確認の通知を優先します()
    {
        最新状態を確認できない失敗を記録する();

        tested.CanOperate.Should().BeFalse();
        tested.CanReload.Should().BeTrue();
        tested.Notice.Should().Be(TimeRecorderViewNotice.StateUnconfirmed);
    }

    [Fact]
    public void 最新状態を再取得中は記録の変更も再取得もできません()
    {
        最新状態を確認できない失敗を記録する();

        tested.BeginOperation();

        tested.CanOperate.Should().BeFalse();
        tested.CanReload.Should().BeFalse();
    }

    [Fact]
    public void 最新状態を確認して再取得が完了すると記録の変更と再取得を許可し以前の失敗を知らせます()
    {
        最新状態を確認できない失敗を記録する();
        tested.BeginOperation();

        tested.ConfirmRecords();
        tested.CompleteOperation();

        tested.IsStateUnconfirmed.Should().BeFalse();
        tested.CanOperate.Should().BeTrue();
        tested.CanReload.Should().BeTrue();
        tested.Notice.Should().Be(TimeRecorderViewNotice.OperationFailed);
    }

    void 最新状態を確認できない失敗を記録する()
    {
        tested.MarkOperationFailed();
        tested.MarkRecordsUnconfirmed();
    }
}
