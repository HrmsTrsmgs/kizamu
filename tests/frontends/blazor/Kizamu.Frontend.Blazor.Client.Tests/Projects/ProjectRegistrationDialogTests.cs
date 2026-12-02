using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Projects;
using Microsoft.AspNetCore.Components;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

/// <summary>登録フォームの入力・ボタン操作の通知、失敗表示、複数表示時のアクセシブルな関連付けを検証します。</summary>
public sealed class ProjectRegistrationDialogTests : IDisposable
{
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();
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
        var tested = ダイアログを描画する(isRegistrationFailed: true);

        tested.Find("[role=alert]").TextContent.Should().Be("プロジェクトの登録結果を確認できませんでした。");
    }

    /// <summary>登録失敗していないときは通知を表示しません。</summary>
    [Fact]
    public void 登録失敗していないときは通知を表示しません()
    {
        var tested = ダイアログを描画する();

        tested.FindAll("[role=alert]").Should().BeEmpty();
    }

    /// <summary>渡されたプロジェクト名を入力欄に表示します。</summary>
    [Fact]
    public void 渡されたプロジェクト名を入力欄に表示します()
    {
        var tested = ダイアログを描画する(projectName: "プロジェクトA");

        tested.Find("input").GetAttribute("value").Should().Be("プロジェクトA");
    }

    /// <summary>名前入力欄の値を変更すると、その文字列が親のコールバックに一度渡ることを確かめます。</summary>
    [Fact]
    public void 変更したプロジェクト名を親へ通知します()
    {
        List<string> 名前の通知 = [];
        var tested = ダイアログを描画する(onNameChanged: 名前の通知.Add);

        tested.Find("input").Change("プロジェクトB");

        名前の通知.Should().Equal("プロジェクトB");
    }

    /// <summary>登録とキャンセルをそれぞれクリックし、選んだ操作のコールバックだけが一度呼ばれることを確かめます。</summary>
    [Theory]
    [InlineData("登録")]
    [InlineData("キャンセル")]
    public void 押したボタンに対応する操作を親へ通知します(string ボタン名)
    {
        List<string> 操作の通知 = [];
        var tested =
            ダイアログを描画する(
                onRegister: () => 操作の通知.Add("登録"),
                onCancel: () => 操作の通知.Add("キャンセル"));

        tested.FindAll("button").Single(it => it.TextContent == ボタン名).Click();

        操作の通知.Should().Equal(ボタン名);
    }

    /// <summary>下書き・失敗状態・ボタンや入力の通知先を指定して登録フォームを描画します。</summary>
    IRenderedComponent<ProjectRegistrationDialog> ダイアログを描画する(
        string projectName = "",
        bool isRegistrationFailed = false,
        Action<string>? onNameChanged = null,
        Action? onRegister = null,
        Action? onCancel = null) =>
        context.Render<ProjectRegistrationDialog>(
            parameters => parameters
                .Add(it => it.ProjectName, projectName)
                .Add(it => it.IsRegistrationFailed, isRegistrationFailed)
                .Add(it => it.ProjectNameChanged, onNameChanged ?? (_ => { }))
                .Add(it => it.OnRegister, onRegister ?? (() => { }))
                .Add(it => it.OnCancel, onCancel ?? (() => { })));

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();
}
