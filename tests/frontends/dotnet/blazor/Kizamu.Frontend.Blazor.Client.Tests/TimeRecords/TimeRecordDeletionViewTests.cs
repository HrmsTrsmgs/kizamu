using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

using static TimeRecordGatewayMocks;

/// <summary>一覧からの記録の削除の確認と、直近に削除した記録を元に戻す表示と操作を検証します。</summary>
public sealed class TimeRecordDeletionViewTests : IDisposable
{
    /// <summary>一覧の先頭に表示する終了済みの記録です。</summary>
    readonly TimeRecord 前の記録 =
        new(Guid.NewGuid(), DateTimeOffset.Parse("2026-08-01T07:00:00Z"), DateTimeOffset.Parse("2026-08-01T08:00:00Z"));
    /// <summary>一覧の二行目に表示し、削除の対象にする終了済みの記録です。</summary>
    readonly TimeRecord 対象の記録 =
        new(Guid.NewGuid(), DateTimeOffset.Parse("2026-08-01T09:00:00Z"), DateTimeOffset.Parse("2026-08-01T10:30:00Z"));
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>確認ダイアログを開くJavaScriptモジュールの呼び出しを記録します。</summary>
    readonly BunitJSModuleInterop module;
    /// <summary>二件の終了済みの記録を返し、削除と復元の要求を観測する記録サービスです。</summary>
    readonly Mock<ITimeRecordGateway> service;

    /// <summary>ケース中の操作と検証に使い回す、二件の記録を表示した記録画面です。</summary>
    IRenderedComponent<TimeRecorderView> Tested => field ??= Arrange記録画面の描画();

    /// <summary>削除と復元が成功する記録サービスと、確認ダイアログを開く呼び出しを観測できる描画環境を用意します。</summary>
    public TimeRecordDeletionViewTests()
    {
        service = 一覧を返す記録サービスを用意する([前の記録, 対象の記録]);
        service.Setup(it => it.DeleteTimeRecordAsync(It.IsAny<TimeRecord>())).Returns(Task.CompletedTask);
        service.Setup(it => it.RestoreTimeRecordAsync(It.IsAny<TimeRecord>())).Returns(Task.CompletedTask);
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(DateTimeOffset.Parse("2026-08-01T11:00:00Z")));
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        module = context.JSInterop.SetupModule();
    }

    /// <summary>二行目の削除ボタンを押すと、その行の開始・終了時刻を示す確認をモーダルとして開くようJavaScriptに一度依頼することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact]
    public async Task 記録の行の削除ボタンを押すとその記録の時刻を示す確認が開きます()
    {
        await 対象の行の削除ボタンを押す();

        Tested.FindAll("[role=dialog] time").Select(it => DateTimeOffset.Parse(it.GetAttribute("datetime") ?? ""))
            .Should().Equal(対象の記録.StartedAt, 対象の記録.EndedAt!.Value);
        module.VerifyInvoke("showModal").Arguments.Should().ContainSingle()
            .Which.ShouldBeElementReferenceTo(Tested.Find("[role=dialog]"));
        service.ShouldHaveReceivedAnyDeleteRequest(Times.Never());
    }

    /// <summary>確認で「削除」を押すと、選んだ行の記録だけの削除を一度要求することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・表示 2] 確認ダイアログから記録の削除を要求するときに解除します。")]
    public async Task 確認で削除を押すと選んだ記録の削除を要求します()
    {
        await 対象の行の削除ボタンを押す();

        await 確認のボタンを押す("削除");

        service.ShouldHaveReceivedDeleteRequest(対象の記録, Times.Once());
        service.ShouldHaveReceivedAnyDeleteRequest(Times.Once());
    }

    /// <summary>確認で「キャンセル」を押すと、削除を要求せずに確認が閉じることを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・表示 3] 確認ダイアログのキャンセルを追加するときに解除します。")]
    public async Task 確認でキャンセルを押すと削除を要求せずに確認を閉じます()
    {
        await 対象の行の削除ボタンを押す();

        await 確認のボタンを押す("キャンセル");

        Tested.FindAll("[role=dialog]").Should().BeEmpty();
        service.ShouldHaveReceivedAnyDeleteRequest(Times.Never());
    }

    /// <summary>記録操作の失敗で最新状態が未確認になると、すべての行の削除ボタンを押せないことを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・表示 4] 一覧の行の削除ボタンに操作可否を反映するときに解除します。")]
    public async Task 記録を操作できない間は各行の削除ボタンを押せません()
    {
        service.Setup(it => it.StartTimeRecordAsync()).ThrowsAsync(new HttpRequestException());

        await ボタンを探す(Tested.FindAll("button"), "記録を開始").ClickAsync(new());

        var 削除ボタン = Tested.FindAll("li button").Where(it => it.TextContent.Trim() == "削除");
        削除ボタン.Should().HaveCount(2).And.OnlyContain(it => it.HasAttribute("disabled"));
    }

    /// <summary>削除の後に「元に戻す」を押すと、削除した記録の復元を一度要求することを確かめます。</summary>
    /// <returns>非同期のテスト操作と検証の完了を表すタスク。</returns>
    [Fact(Skip = "[記録の削除・表示 5] 直近に削除した記録を元に戻すボタンを追加するときに解除します。")]
    public async Task 記録を削除した後に元に戻すを押すとその記録の復元を要求します()
    {
        await 対象の行の削除ボタンを押す();
        await 確認のボタンを押す("削除");

        await ボタンを探す(Tested.FindAll("button"), "元に戻す").ClickAsync(new());

        service.ShouldHaveReceivedRestoreRequest(対象の記録, Times.Once());
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>一覧の二行目にある削除ボタンを押します。</summary>
    /// <returns>押した操作の処理の完了を表すタスク。</returns>
    Task 対象の行の削除ボタンを押す() =>
        ボタンを探す(Tested.FindAll("li")[1].QuerySelectorAll("button"), "削除").ClickAsync(new());

    /// <summary>開いている確認ダイアログのボタンを押します。</summary>
    /// <param name="name">押すボタンの表示名。</param>
    /// <returns>押した操作の処理の完了を表すタスク。</returns>
    Task 確認のボタンを押す(string name) => ボタンを探す(Tested.FindAll("[role=dialog] button"), name).ClickAsync(new());

    /// <summary>指定した表示名を持つ唯一のボタンを取得します。</summary>
    /// <param name="buttons">探す範囲にあるボタン。</param>
    /// <param name="name">探すボタンの表示名。</param>
    /// <returns>表示名が一致するボタン。</returns>
    static IElement ボタンを探す(IEnumerable<IElement> buttons, string name) =>
        buttons.Single(it => it.TextContent.Trim() == name);

    /// <summary>プロジェクト未指定で二件の記録を取得済みの記録画面を用意します。</summary>
    /// <returns>描画済みの記録画面。</returns>
    IRenderedComponent<TimeRecorderView> Arrange記録画面の描画()
    {
        var recorder = new TimeRecorderViewModel(service.Object);
        return context.Render<TimeRecorderView>(
            parameters => parameters
                .Add(it => it.ViewModel, recorder)
                .Add(it => it.OnLoad, recorder.LoadAsync)
                .Add(it => it.OnToggleRecording, recorder.ToggleRecordingAsync));
    }
}
