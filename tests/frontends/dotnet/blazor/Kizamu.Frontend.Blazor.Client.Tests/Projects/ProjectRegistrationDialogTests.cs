using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Projects;
using Microsoft.AspNetCore.Components;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

/// <summary>登録フォームの入力・ボタン操作の通知、失敗表示、複数表示時のアクセシブルな関連付けを検証します。</summary>
public sealed class ProjectRegistrationDialogTests : IDisposable
{
    /// <summary>描画済みの要素をモーダルとして開くJavaScript関数の呼び出し名です。</summary>
    const string モーダルを開くJS関数 = "showModal";

    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
    /// <summary>ダイアログを開くJavaScriptモジュールの呼び出しを記録します。</summary>
    readonly BunitJSModuleInterop module;
    /// <summary>ダイアログから親へ通知された変更後の名前です。</summary>
    readonly List<string> 名前の通知 = [];
    /// <summary>ダイアログから親へ通知されたボタン操作です。</summary>
    readonly List<string> 操作の通知 = [];
    /// <summary>空の下書きと正常状態を使って描画する通常の登録フォームです。</summary>
    IRenderedComponent<ProjectRegistrationDialog> Tested => field ??= Arrangeダイアログ();

    /// <summary>見出しや入力欄の参照先を比較するため、同じ画面に二つのフォームを描画します。</summary>
    IRenderedComponent<IComponent> 二つのダイアログ =>
        field ??=
            context.Render(
                builder =>
                {
                    builder.OpenComponent<ProjectRegistrationDialog>(0);
                    builder.AddComponentParameter(1, nameof(ProjectRegistrationDialog.ProjectName), "");
                    builder.AddComponentParameter(2, nameof(ProjectRegistrationDialog.IsRegistrationOpen), (Func<bool>)(() => true));
                    builder.AddComponentParameter(3, nameof(ProjectRegistrationDialog.OnRegistrationCompleted), EventCallback.Factory.Create(this, () => { }));
                    builder.CloseComponent();

                    builder.OpenComponent<ProjectRegistrationDialog>(4);
                    builder.AddComponentParameter(5, nameof(ProjectRegistrationDialog.ProjectName), "");
                    builder.AddComponentParameter(6, nameof(ProjectRegistrationDialog.IsRegistrationOpen), (Func<bool>)(() => true));
                    builder.AddComponentParameter(7, nameof(ProjectRegistrationDialog.OnRegistrationCompleted), EventCallback.Factory.Create(this, () => { }));
                    builder.CloseComponent();
                });

    /// <summary>ダイアログの表示を担当するJavaScriptモジュールをテスト用に設定します。</summary>
    public ProjectRegistrationDialogTests()
    {
        module = context.JSInterop.SetupModule("./project-registration-dialog.js");
        module.SetupVoid(モーダルを開くJS関数, _ => true).SetVoidResult();
        module.SetupVoid("closeModal", _ => true).SetVoidResult();
    }

    /// <summary>初回描画時に、描画されたdialog要素をモーダルとして開くようJavaScriptに依頼することを確かめます。</summary>
    [Fact]
    public void 登録ダイアログの初回描画でモーダル表示をブラウザーに依頼します()
    {
        var tested = Arrangeダイアログ();

        var 呼び出し = module.VerifyInvoke(モーダルを開くJS関数);
        呼び出し.Arguments.Should().ContainSingle().Which.ShouldBeElementReferenceTo(tested.Find("dialog"));
    }

    /// <summary>ダイアログを二つ表示したとき、見出しの ID が重ならず、各 aria-labelledby が自分の見出しを指すことを確かめます。</summary>
    [Fact]
    public void 二つの登録ダイアログはそれぞれの見出しを参照します()
    {
        var (見出しのID, 見出しへの参照) = HeadingReferenceReader.Read(二つのダイアログ, "[role=dialog]");

        二つのダイアログ.FindAll("h2").Should().HaveCount(2);
        見出しのID.Should().HaveCount(2).And.OnlyHaveUniqueItems().And.OnlyContain(it => !string.IsNullOrEmpty(it));
        見出しへの参照.Should().Equal(見出しのID);
    }

    /// <summary>二つの名前入力欄に異なる ID が付き、それぞれのラベルの for 属性が対応する欄を指すことを確かめます。</summary>
    [Fact]
    public void 二つの登録ダイアログのラベルはそれぞれの名前入力欄を参照します()
    {
        var 名前入力欄のID =
            from input in 二つのダイアログ.FindAll("input")
            select input.Id;
        var ラベルの参照先 =
            from label in 二つのダイアログ.FindAll("label")
            select label.GetAttribute("for");

        名前入力欄のID.Should().HaveCount(2).And.OnlyHaveUniqueItems();
        ラベルの参照先.Should().Equal(名前入力欄のID);
    }

    /// <summary>登録失敗時は通知を表示します。</summary>
    [Fact]
    public void 登録失敗時は通知を表示します()
    {
        var tested = Arrangeダイアログ(isRegistrationFailed: true);

        tested.Find("[role=alert]").TextContent.Should().Be("プロジェクトの登録結果を確認できませんでした。");
    }

    /// <summary>登録失敗していないときは通知を表示しません。</summary>
    [Fact]
    public void 登録失敗していないときは通知を表示しません()
    {
        Tested.FindAll("[role=alert]").Should().BeEmpty();
    }

    /// <summary>渡されたプロジェクト名を入力欄に表示します。</summary>
    [Fact]
    public void 渡されたプロジェクト名を入力欄に表示します()
    {
        var tested = Arrangeダイアログ(projectName: "プロジェクトA");

        tested.Find("input").GetAttribute("value").Should().Be("プロジェクトA");
    }

    /// <summary>名前入力欄の値を変更すると、その文字列が親のコールバックに一度渡ることを確かめます。</summary>
    [Fact]
    public void 変更したプロジェクト名を親へ通知します()
    {
        Tested.Find("input").Change("プロジェクトB");

        名前の通知.Should().Equal("プロジェクトB");
    }

    /// <summary>登録とキャンセルをそれぞれクリックし、選んだ操作のコールバックだけが一度呼ばれることを確かめます。</summary>
    [Theory]
    [InlineData("登録")]
    [InlineData("キャンセル")]
    public void 押したボタンに対応する操作を親へ通知します(string ボタン名)
    {
        Tested.FindAll("button").Single(it => it.TextContent == ボタン名).Click();

        操作の通知.Should().Equal(ボタン名);
    }

    /// <summary>キャンセル時は描画したダイアログを閉じてから親へ一度通知することを確かめます。</summary>
    [Fact]
    public async Task キャンセル時はダイアログを閉じてから親へ一度通知します()
    {
        var (tested, 閉じる処理) = Arrange終了待ちのダイアログ();
        var 開いたダイアログ = module.VerifyInvoke(モーダルを開くJS関数)
            .Arguments.Should().ContainSingle().Which;
        開いたダイアログ.ShouldBeElementReferenceTo(tested.Find("dialog"));

        var クリック = tested.FindAll("button").Single(it => it.TextContent == "キャンセル").ClickAsync(new());

        var 呼び出し = module.VerifyInvoke("closeModal");
        呼び出し.Arguments.Should().ContainSingle().Which.Should().Be(開いたダイアログ);
        操作の通知.Should().BeEmpty();
        閉じる処理.SetVoidResult();
        await クリック;
        操作の通知.Should().Equal("キャンセル");
    }

    /// <summary>モーダル表示の完了前にキャンセルした場合、表示後に閉じて親へ一度通知することを確かめます。</summary>
    [Fact]
    public async Task モーダル表示の完了前にキャンセルすると表示後に閉じて親へ一度通知します()
    {
        var (tested, 表示処理, 閉じる処理, 閉じる呼び出し) =
            ArrangeForモーダル表示の完了前にキャンセルすると表示後に閉じて親へ一度通知します();
        Task? キャンセル = null;
        var 表示完了 = false;
        var 終了完了 = false;

        try
        {
            module.VerifyInvoke(モーダルを開くJS関数);
            キャンセル = tested.FindAll("button").Single(it => it.TextContent == "キャンセル").ClickAsync(new());

            キャンセル.IsCompleted.Should().BeFalse();
            module.VerifyNotInvoke("closeModal");
            操作の通知.Should().BeEmpty();
            表示処理.SetVoidResult();
            表示完了 = true;
            await 閉じる呼び出し.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);
            await tested.InvokeAsync(() => { module.VerifyInvoke("closeModal"); });
            キャンセル.IsCompleted.Should().BeFalse();
            操作の通知.Should().BeEmpty();
            閉じる処理.SetVoidResult();
            終了完了 = true;
            await キャンセル.WaitAsync(TimeSpan.FromSeconds(1), Xunit.TestContext.Current.CancellationToken);

            操作の通知.Should().Equal("キャンセル");
        }
        finally
        {
            if (!表示完了) 表示処理.SetVoidResult();
            if (!終了完了) 閉じる処理.SetVoidResult();
            if (キャンセル is not null)
            {
#pragma warning disable xUnit1051 // テストが取り消されても、解放後の処理を待ちます。
                await Task.WhenAny(キャンセル, Task.Delay(TimeSpan.FromSeconds(1), CancellationToken.None));
#pragma warning restore xUnit1051
                if (キャンセル.IsFaulted) _ = キャンセル.Exception;
            }
        }
    }

    /// <summary>表示と終了を保留し、終了のJavaScript呼び出しを待てるダイアログを描画します。</summary>
    (IRenderedComponent<ProjectRegistrationDialog> Dialog, JSRuntimeInvocationHandler Show,
        JSRuntimeInvocationHandler Close, Task CloseCalled)
        ArrangeForモーダル表示の完了前にキャンセルすると表示後に閉じて親へ一度通知します()
    {
        var show = module.SetupVoid(モーダルを開くJS関数, _ => true);
        var closeCalled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var close = module.SetupVoid("closeModal", _ =>
        {
            closeCalled.TrySetResult();
            return true;
        });
        return (Arrangeダイアログ(), show, close, closeCalled.Task);
    }

    /// <summary>表示完了前に親が閉じた場合も、モーダルの終了が完了するまで描画済みのダイアログを保持することを確かめます。</summary>
    [Fact(Skip = "F04-04 親の開閉要求を受ける境界が未決定です。境界を決めてテストをつなぎ、表示完了前に親が閉じた場合の DOM の保持と除去を検証するとき解除します。")]
    public void モーダル表示の完了前に親が閉じると終了完了後にダイアログを除去します()
    {
        var (tested, 表示処理, 閉じる処理) = Arrange表示と終了待ちのダイアログ();
        var 開いたダイアログ = module.VerifyInvoke(モーダルを開くJS関数)
            .Arguments.Should().ContainSingle().Which;
        開いたダイアログ.ShouldBeElementReferenceTo(tested.Find("dialog"));

        tested.Render(親の開閉指定(isOpen: false));

        tested.FindAll("dialog").Should().ContainSingle();
        module.VerifyNotInvoke("closeModal");
        表示処理.SetVoidResult();
        tested.WaitForAssertion(() => module.VerifyInvoke("closeModal"));
        module.VerifyInvoke("closeModal").Arguments.Should().ContainSingle().Which.Should().Be(開いたダイアログ);
        tested.FindAll("dialog").Should().ContainSingle();
        閉じる処理.SetVoidResult();
        tested.WaitForAssertion(() => tested.FindAll("dialog").Should().BeEmpty());
    }

    /// <summary>親がモーダルの終了中に再び開くよう指定すると、終了後に再表示することを確かめます。</summary>
    [Fact(Skip = "F04-05 親の開閉要求を受ける境界が未決定です。境界を決めてテストをつなぎ、終了中に親が再度開いた場合の再表示を検証するとき解除します。")]
    public void 親がダイアログの終了中に再び開くと終了後にモーダルを再表示します()
    {
        var (tested, 閉じる処理) = Arrange終了待ちのダイアログ();
        module.VerifyInvoke(モーダルを開くJS関数, 1);

        tested.Render(親の開閉指定(isOpen: false));
        tested.WaitForAssertion(() => module.VerifyInvoke("closeModal"));
        tested.Render(親の開閉指定(isOpen: true));

        module.VerifyInvoke(モーダルを開くJS関数, 1);
        tested.FindAll("dialog").Should().ContainSingle();
        閉じる処理.SetVoidResult();
        tested.WaitForAssertion(() => module.VerifyInvoke(モーダルを開くJS関数, 2));
        tested.FindAll("dialog").Should().ContainSingle();
    }

    /// <summary>登録後のモーダル終了中にキャンセルされても、終了後に親へ一度通知することを確かめます。</summary>
    [Fact(Skip = "F04-06 親の開閉要求を受ける境界が未決定です。境界を決めてテストをつなぎ、登録後の終了中に届いた cancel イベントの通知順と回数を検証するとき解除します。")]
    public async Task 登録後にダイアログを閉じている間のcancelイベントは終了後に親へ一度通知します()
    {
        var (tested, 閉じる処理) = Arrange終了待ちのダイアログ();

        tested.FindAll("button").Single(it => it.TextContent == "登録").Click();
        tested.Render(親の開閉指定(isOpen: false));
        tested.WaitForAssertion(() => module.VerifyInvoke("closeModal"));
        var キャンセル = tested.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);
        キャンセル.IsCompleted.Should().BeFalse();
        操作の通知.Should().Equal("登録");
        閉じる処理.SetVoidResult();
        await キャンセル;

        操作の通知.Should().Equal("登録", "キャンセル");
    }

    /// <summary>登録ダイアログの cancel イベントを親に一度通知することを確かめます。</summary>
    [Fact]
    public void 登録ダイアログがcancelイベントを受けるとキャンセルを親へ一度通知します()
    {
        var tested = Arrangeダイアログ();

        tested.Find("dialog").TriggerEvent("oncancel", EventArgs.Empty);

        操作の通知.Should().Equal("キャンセル");
    }

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>モーダルの表示と終了をそれぞれ後から完了できるようにして描画します。</summary>
    (IRenderedComponent<ProjectRegistrationDialog> Dialog, JSRuntimeInvocationHandler Show, JSRuntimeInvocationHandler Close)
        Arrange表示と終了待ちのダイアログ()
    {
        var show = module.SetupVoid(モーダルを開くJS関数, _ => true);
        var (dialog, close) = Arrange終了待ちのダイアログ();
        return (dialog, show, close);
    }

    /// <summary>モーダルを閉じる処理を後から完了できるようにして描画します。</summary>
    (IRenderedComponent<ProjectRegistrationDialog> Dialog, JSRuntimeInvocationHandler Close)
        Arrange終了待ちのダイアログ()
    {
        var close = module.SetupVoid("closeModal", _ => true);
        return (Arrangeダイアログ(), close);
    }

    /// <summary>保留ケースで親の開閉要求を渡す仮の入口です。各ケースの解除時に確定した入口へ合わせます。</summary>
    static ParameterView 親の開閉指定(bool isOpen) =>
        ParameterView.FromDictionary(new Dictionary<string, object?> { ["IsOpen"] = isOpen });

    /// <summary>下書きと失敗状態を指定し、親への入力・ボタン操作通知を記録するフォームを描画します。</summary>
    IRenderedComponent<ProjectRegistrationDialog> Arrangeダイアログ(
        string projectName = "",
        bool isRegistrationFailed = false) =>
        context.Render<ProjectRegistrationDialog>(
            parameters => parameters
                .Add(it => it.ProjectName, projectName)
                .Add(it => it.IsRegistrationFailed, isRegistrationFailed)
                .Add(it => it.ProjectNameChanged, 名前の通知.Add)
                .Add(it => it.OnRegister, () => 操作の通知.Add("登録"))
                .Add(it => it.IsRegistrationOpen, () => true)
                .Add(it => it.OnRegistrationCompleted, () => { })
                .Add(it => it.OnCancel, () => 操作の通知.Add("キャンセル")));
}
