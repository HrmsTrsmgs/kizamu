using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.Authentication;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

/// <summary>記録の削除と、直近に削除した記録を元に戻す操作による画面状態の変化を検証します。</summary>
public sealed class TimeRecorderViewModelDeletionTests
{
    /// <summary>一覧の記録の時刻をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 基準時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>一覧で削除の対象より前に並ぶ終了済みの記録です。</summary>
    readonly TimeRecord 前の記録 = new(Guid.NewGuid(), 基準時刻.AddHours(-3), 基準時刻.AddHours(-2));
    /// <summary>通常の削除の対象にする終了済みの記録です。</summary>
    readonly TimeRecord 対象の記録 = new(Guid.NewGuid(), 基準時刻.AddHours(-2), 基準時刻.AddHours(-1));
    /// <summary>一覧で削除の対象より後に並ぶ終了済みの記録です。</summary>
    readonly TimeRecord 後の記録 = new(Guid.NewGuid(), 基準時刻.AddHours(-1), 基準時刻);
    /// <summary>開始の応答で返り、進行中の一覧にも使う記録です。</summary>
    readonly TimeRecord 進行中の記録 = new(Guid.NewGuid(), 基準時刻, null);

    /// <summary>一覧や記録操作への応答をテストから指定できる記録サービスです。</summary>
    readonly StubTimeRecordGateway service;
    /// <summary>削除と復元の結果を一覧と操作可否から確認する画面状態です。</summary>
    readonly TimeRecorderViewModel tested;

    /// <summary>進行中の記録の開始と終了に応答できる、初回一覧取得前の状態を用意します。</summary>
    public TimeRecorderViewModelDeletionTests()
    {
        service = new(進行中の記録, 進行中の記録.End(基準時刻.AddHours(1)));
        tested = new(service);
    }

    /// <summary>削除を一度要求し、応答後に対象だけが一覧からなくなることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録を削除するとその記録の削除を要求し一覧からなくなります()
    {
        await Arrange初回一覧([前の記録, 対象の記録, 後の記録]);

        await tested.DeleteRecordAsync(対象の記録);

        service.DeleteRequests.Should().Equal(対象の記録);
        tested.Records.Should().Equal(前の記録, 後の記録);
    }

    /// <summary>進行中の記録を削除すると、進行中の作業がなく、次の操作を受け付ける状態になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 進行中の記録を削除すると待機中になり次の記録を開始できます()
    {
        await Arrange初回一覧([前の記録, 進行中の記録]);

        await tested.DeleteRecordAsync(進行中の記録);

        tested.ActiveRecord.Should().BeNull();
        tested.CanOperate.Should().BeTrue();
    }

    /// <summary>進行中の記録の削除では、終了を要求せずに削除を一度要求し、対象が一覧からなくなることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 進行中の記録を削除すると終了を要求せずに削除を要求し一覧からなくなります()
    {
        await Arrange初回一覧([前の記録, 進行中の記録]);

        await tested.DeleteRecordAsync(進行中の記録);

        service.DeleteRequests.Should().Equal(進行中の記録);
        service.EndRequests.Should().BeEmpty();
        tested.Records.Should().Equal(前の記録);
    }

    /// <summary>別の操作の応答を待つ間は、削除の要求を送らないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始の応答を待つ間は記録の削除を要求しません()
    {
        await Arrange初回一覧([対象の記録]);
        var 応答 = service.DelayStartResponse();
        var 開始 = tested.ToggleRecordingAsync();

        await tested.DeleteRecordAsync(対象の記録);

        service.DeleteRequests.Should().BeEmpty();
        応答.SetResult(進行中の記録);
        await 開始;
        tested.Records.Should().Equal(対象の記録, 進行中の記録);
    }

    /// <summary>削除に成功すると、元に戻す対象としてその記録を示すことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録を削除すると元に戻す対象としてその記録を示します()
    {
        await Arrange初回一覧([対象の記録]);

        await tested.DeleteRecordAsync(対象の記録);

        tested.RestorableRecord.Should().BeSameAs(対象の記録);
    }

    /// <summary>削除に失敗すると、一覧を変えずに最新状態を未確認とし、元に戻す対象も示さないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録の削除に失敗すると一覧を残して最新状態を未確認にします()
    {
        await Arrange初回一覧([前の記録, 対象の記録]);
        service.DeleteResponse = Task.FromException(new HttpRequestException());

        await tested.DeleteRecordAsync(対象の記録);

        tested.Records.Should().Equal(前の記録, 対象の記録);
        tested.IsStateUnconfirmed.Should().BeTrue();
        tested.RestorableRecord.Should().BeNull();
    }

    /// <summary>削除で認証切れが判明すると、最新状態の未確認ではなく再ログインが必要な状態になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録の削除で認証エラーになると一覧を残して再ログインが必要になります()
    {
        await Arrange初回一覧([対象の記録]);
        service.DeleteResponse = Task.FromException(new AuthenticationRequiredException());

        await tested.DeleteRecordAsync(対象の記録);

        tested.Records.Should().Equal(対象の記録);
        tested.IsAuthenticationRequired.Should().BeTrue();
        tested.IsStateUnconfirmed.Should().BeFalse();
    }

    /// <summary>元に戻すと復元を一度要求し、応答後に記録が削除前と同じ位置に戻ることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 削除した記録を元に戻すと復元を要求し一覧の元の位置に戻ります()
    {
        await Arrange対象の記録を削除した一覧([前の記録, 対象の記録, 後の記録]);

        await tested.RestoreDeletedRecordAsync();

        service.RestoreRequests.Should().Equal(対象の記録);
        tested.Records.Should().Equal(前の記録, 対象の記録, 後の記録);
    }

    /// <summary>別の操作の応答を待つ間は、復元の要求を送らないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始の応答を待つ間は記録の復元を要求しません()
    {
        await Arrange対象の記録を削除した一覧([対象の記録]);
        var 応答 = service.DelayStartResponse();
        var 開始 = tested.ToggleRecordingAsync();

        await tested.RestoreDeletedRecordAsync();

        service.RestoreRequests.Should().BeEmpty();
        応答.SetResult(進行中の記録);
        await 開始;
        tested.Records.Should().Equal(進行中の記録);
    }

    /// <summary>元に戻した後は、元に戻す対象が残らないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 削除した記録を元に戻した後は元に戻す対象がなくなります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録]);

        await tested.RestoreDeletedRecordAsync();

        tested.RestorableRecord.Should().BeNull();
    }

    /// <summary>削除の後に次の記録を開始すると、元に戻す対象がなくなることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録を削除した後に次の記録を開始すると元に戻す対象がなくなります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録]);

        await tested.ToggleRecordingAsync();

        tested.ActiveRecord.Should().BeSameAs(進行中の記録);
        tested.RestorableRecord.Should().BeNull();
    }

    /// <summary>次の記録開始の応答を待つ間は、元に戻す対象が削除した記録のままであることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録開始の応答を待つ間は元に戻す対象が残ります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録]);
        var 応答 = service.DelayStartResponse();

        var 開始 = tested.ToggleRecordingAsync();

        tested.RestorableRecord.Should().BeSameAs(対象の記録);
        応答.SetResult(進行中の記録);
        await 開始;
    }

    /// <summary>削除の後に進行中の記録を終了すると、元に戻す対象がなくなることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録を削除した後に進行中の記録を終了すると元に戻す対象がなくなります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録, 進行中の記録]);

        await tested.ToggleRecordingAsync();

        tested.ActiveRecord.Should().BeNull();
        tested.RestorableRecord.Should().BeNull();
    }

    /// <summary>続けて別の記録を削除すると、元に戻す対象が後から削除した記録に替わることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 別の記録を続けて削除すると元に戻す対象が後から削除した記録に替わります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録, 後の記録]);

        await tested.DeleteRecordAsync(後の記録);

        tested.RestorableRecord.Should().BeSameAs(後の記録);
    }

    /// <summary>復元に失敗すると、記録を一覧に戻さずに最新状態を未確認とすることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 削除した記録を元に戻せないと一覧を変えずに最新状態を未確認にします()
    {
        await Arrange対象の記録を削除した一覧([前の記録, 対象の記録]);
        service.RestoreResponse = Task.FromException(new HttpRequestException());

        await tested.RestoreDeletedRecordAsync();

        tested.Records.Should().Equal(前の記録);
        tested.IsStateUnconfirmed.Should().BeTrue();
    }

    /// <summary>復元に失敗しても、元に戻す対象が削除した記録のままであることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 13] 復元の失敗後も元に戻す対象を保つことを固定するときに解除します。")]
    public async Task 削除した記録を元に戻せないと元に戻す対象が残ります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録]);
        service.RestoreResponse = Task.FromException(new HttpRequestException());

        await tested.RestoreDeletedRecordAsync();

        tested.RestorableRecord.Should().BeSameAs(対象の記録);
    }

    /// <summary>復元で認証切れが判明すると、再ログインが必要な状態になることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 14] 復元の認証切れの扱いを固定するときに解除します。")]
    public async Task 記録の復元で認証エラーになると再ログインが必要になります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録]);
        service.RestoreResponse = Task.FromException(new AuthenticationRequiredException());

        await tested.RestoreDeletedRecordAsync();

        tested.IsAuthenticationRequired.Should().BeTrue();
    }

    /// <summary>削除の応答を待つ間は、記録開始の要求を送らないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 15] 削除の応答待ち中の操作の抑止を固定するときに解除します。")]
    public async Task 記録の削除の応答を待つ間は次の記録の開始を要求しません()
    {
        await Arrange初回一覧([対象の記録]);
        var 応答 = service.DelayDeleteResponse();
        var 削除 = tested.DeleteRecordAsync(対象の記録);

        await tested.ToggleRecordingAsync();

        service.StartProjectRequests.Should().BeEmpty();
        応答.SetResult();
        await 削除;
    }

    /// <summary>削除の応答を待つ間は、進行中の記録の終了を要求しないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 16] 削除の応答待ち中の操作の抑止を固定するときに解除します。")]
    public async Task 記録の削除の応答を待つ間は記録の終了を要求しません()
    {
        await Arrange初回一覧([対象の記録, 進行中の記録]);
        var 応答 = service.DelayDeleteResponse();
        var 削除 = tested.DeleteRecordAsync(対象の記録);

        await tested.ToggleRecordingAsync();

        service.EndRequests.Should().BeEmpty();
        応答.SetResult();
        await 削除;
    }

    /// <summary>削除の応答を待つ間は、別の記録の削除を要求しないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 17] 削除の応答待ち中の操作の抑止を固定するときに解除します。")]
    public async Task 記録の削除の応答を待つ間は別の記録の削除を要求しません()
    {
        await Arrange初回一覧([対象の記録, 後の記録]);
        var 応答 = service.DelayDeleteResponse();
        var 削除 = tested.DeleteRecordAsync(対象の記録);

        var 別の削除 = tested.DeleteRecordAsync(後の記録);

        service.DeleteRequests.Should().Equal(対象の記録);
        応答.SetResult();
        await Task.WhenAll(削除, 別の削除);
    }

    /// <summary>復元の応答を待つ間は、記録開始の要求を送らないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 18] 復元の応答待ち中の操作の抑止を固定するときに解除します。")]
    public async Task 記録の復元の応答を待つ間は次の記録の開始を要求しません()
    {
        await Arrange対象の記録を削除した一覧([対象の記録]);
        var 応答 = service.DelayRestoreResponse();
        var 復元 = tested.RestoreDeletedRecordAsync();

        await tested.ToggleRecordingAsync();

        service.StartProjectRequests.Should().BeEmpty();
        応答.SetResult();
        await 復元;
    }

    /// <summary>復元の応答を待つ間は、進行中の記録の終了を要求しないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 19] 復元の応答待ち中の操作の抑止を固定するときに解除します。")]
    public async Task 記録の復元の応答を待つ間は記録の終了を要求しません()
    {
        await Arrange対象の記録を削除した一覧([対象の記録, 進行中の記録]);
        var 応答 = service.DelayRestoreResponse();
        var 復元 = tested.RestoreDeletedRecordAsync();

        await tested.ToggleRecordingAsync();

        service.EndRequests.Should().BeEmpty();
        応答.SetResult();
        await 復元;
    }

    /// <summary>復元の応答を待つ間は、別の記録の削除を要求しないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 20] 復元の応答待ち中の操作の抑止を固定するときに解除します。")]
    public async Task 記録の復元の応答を待つ間は別の記録の削除を要求しません()
    {
        await Arrange対象の記録を削除した一覧([対象の記録, 後の記録]);
        var 応答 = service.DelayRestoreResponse();
        var 復元 = tested.RestoreDeletedRecordAsync();

        await tested.DeleteRecordAsync(後の記録);

        service.DeleteRequests.Should().Equal(対象の記録);
        応答.SetResult();
        await 復元;
    }

    /// <summary>記録終了の応答を待つ間は、元に戻す対象が削除した記録のままであることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 21] 終了の応答が確定する前は元に戻す対象を保つことを固定するときに解除します。")]
    public async Task 記録終了の応答を待つ間は元に戻す対象が残ります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録, 進行中の記録]);
        var 応答 = service.DelayEndResponse();

        var 終了 = tested.ToggleRecordingAsync();

        tested.RestorableRecord.Should().BeSameAs(対象の記録);
        応答.SetResult(service.EndedRecord);
        await 終了;
    }

    /// <summary>記録の終了に失敗しても、元に戻す対象が削除した記録のままであることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 22] 記録の終了の失敗後も元に戻す対象を保つことを固定するときに解除します。")]
    public async Task 記録の終了に失敗すると元に戻す対象が残ります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録, 進行中の記録]);
        service.EndResponse = Task.FromException<TimeRecord>(new HttpRequestException());

        await tested.ToggleRecordingAsync();

        tested.RestorableRecord.Should().BeSameAs(対象の記録);
    }

    /// <summary>次の削除に失敗しても、元に戻す対象が前に削除した記録のままであることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・画面の状態 23] 次の削除の失敗後も前の元に戻す対象を保つことを固定するときに解除します。")]
    public async Task 別の記録の削除に失敗すると前の元に戻す対象が残ります()
    {
        await Arrange対象の記録を削除した一覧([対象の記録, 後の記録]);
        service.DeleteResponse = Task.FromException(new HttpRequestException());

        await tested.DeleteRecordAsync(後の記録);

        tested.RestorableRecord.Should().BeSameAs(対象の記録);
    }

    /// <summary>指定した一覧を取得して画面に反映し、記録を操作できる状態にします。</summary>
    /// <param name="records">初回取得で返す、対象の記録を含む一覧。</param>
    /// <returns>初回一覧の反映の完了を表すタスク。</returns>
    async Task Arrange初回一覧(ImmutableArray<TimeRecord> records)
    {
        service.Records = records;
        await tested.LoadAsync();
    }

    /// <summary>指定した一覧から対象の記録を削除し、元に戻せる状態にします。</summary>
    /// <param name="records">初回取得で返す、対象の記録を含む一覧。</param>
    /// <returns>対象の記録が元に戻す対象になったことを確認し終えると完了します。</returns>
    async Task Arrange対象の記録を削除した一覧(ImmutableArray<TimeRecord> records)
    {
        await Arrange初回一覧(records);
        await tested.DeleteRecordAsync(対象の記録);
        tested.RestorableRecord.Should().BeSameAs(対象の記録);
    }
}
