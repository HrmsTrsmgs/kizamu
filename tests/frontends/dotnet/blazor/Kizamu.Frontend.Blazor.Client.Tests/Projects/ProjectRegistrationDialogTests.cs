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
                    builder.CloseComponent();

                    builder.OpenComponent<ProjectRegistrationDialog>(2);
                    builder.AddComponentParameter(3, nameof(ProjectRegistrationDialog.ProjectName), "");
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
        var (tested, 閉じる処理) = ArrangeForキャンセル時はダイアログを閉じてから親へ一度通知します();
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

    /// <summary>モーダルを閉じる処理を後から完了できるようにして描画します。</summary>
    (IRenderedComponent<ProjectRegistrationDialog> Dialog, JSRuntimeInvocationHandler Close)
        ArrangeForキャンセル時はダイアログを閉じてから親へ一度通知します()
    {
        var close = module.SetupVoid("closeModal", _ => true);
        return (Arrangeダイアログ(), close);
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
                .Add(it => it.OnCancel, () => 操作の通知.Add("キャンセル")));
}
