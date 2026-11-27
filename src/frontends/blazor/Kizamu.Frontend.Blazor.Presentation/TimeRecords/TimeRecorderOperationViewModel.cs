namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>記録操作の進行状況から、操作可否と利用者へ知らせる内容を管理します。</summary>
internal sealed class TimeRecorderOperationViewModel
{
    /// <summary>記録操作または状態確認の通信中かどうかを取得します。</summary>
    public bool IsBusy { get; private set; }

    /// <summary>操作失敗後の最新状態を確認できていないかどうかを取得します。</summary>
    public bool IsStateUnconfirmed { get; private set; }

    /// <summary>開始・終了操作を受け付ける状態かどうかを取得します。</summary>
    public bool CanOperate => !IsBusy && !IsStateUnconfirmed;

    /// <summary>利用者による一覧の再取得を受け付ける状態かどうかを取得します。</summary>
    public bool CanReload => !IsBusy;

    /// <summary>利用者の操作で失敗が発生したかどうかを取得します。</summary>
    public bool HasOperationFailed { get; private set; }

    /// <summary>状態が未確認の間は再取得の案内を優先し、確認後は操作失敗を知らせます。</summary>
    public TimeRecorderViewNotice Notice => (IsStateUnconfirmed, HasOperationFailed) switch
    {
        (true, _) => TimeRecorderViewNotice.StateUnconfirmed,
        (_, true) => TimeRecorderViewNotice.OperationFailed,
        _ => TimeRecorderViewNotice.None,
    };

    /// <summary>操作が完了するまで追加の操作を止めます。</summary>
    public void BeginOperation() => IsBusy = true;

    /// <summary>今回の操作の完了を反映します。以前の失敗通知は残します。</summary>
    public void CompleteOperation() => IsBusy = false;

    /// <summary>利用者の操作に失敗したことを記録します。</summary>
    public void MarkOperationFailed() => HasOperationFailed = true;

    /// <summary>記録の最新状態が確認できないことを記録します。</summary>
    public void MarkRecordsUnconfirmed() => IsStateUnconfirmed = true;

    /// <summary>最新の記録を確認できたことを記録します。</summary>
    public void ConfirmRecords() => IsStateUnconfirmed = false;
}
