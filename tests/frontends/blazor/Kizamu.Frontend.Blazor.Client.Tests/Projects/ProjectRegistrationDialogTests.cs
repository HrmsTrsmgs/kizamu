using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Client.Projects;
using Microsoft.AspNetCore.Components;

namespace Kizamu.Frontend.Blazor.Client.Tests.Projects;

public sealed class ProjectRegistrationDialogTests : IDisposable
{
    readonly BunitContext context = new();
    IRenderedComponent<IComponent> 二つのダイアログ =>
        field ??=
            context.Render(builder =>
            {
                builder.OpenComponent<ProjectRegistrationDialog>(0);
                builder.AddComponentParameter(1, nameof(ProjectRegistrationDialog.ProjectName), "");
                builder.CloseComponent();

                builder.OpenComponent<ProjectRegistrationDialog>(2);
                builder.AddComponentParameter(3, nameof(ProjectRegistrationDialog.ProjectName), "");
                builder.CloseComponent();
            });

    [Fact]
    public void 二つの登録ダイアログはそれぞれの見出しを参照します()
    {
        var (見出しのID, 見出しへの参照) = HeadingReferenceReader.Read(二つのダイアログ, "[role=dialog]");

        二つのダイアログ.FindAll("h2").Should().HaveCount(2);
        見出しのID.Should().HaveCount(2).And.OnlyHaveUniqueItems().And.OnlyContain(it => !string.IsNullOrEmpty(it));
        見出しへの参照.Should().Equal(見出しのID);
    }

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

    [Fact]
    public void 登録失敗時は通知を表示します()
    {
        var tested = ダイアログを描画する(isRegistrationFailed: true);

        tested.Find("[role=alert]").TextContent.Should().Be("プロジェクトの登録結果を確認できませんでした。");
    }

    [Fact]
    public void 登録失敗していないときは通知を表示しません()
    {
        var tested = ダイアログを描画する();

        tested.FindAll("[role=alert]").Should().BeEmpty();
    }

    [Fact]
    public void 渡されたプロジェクト名を入力欄に表示します()
    {
        var tested = ダイアログを描画する(projectName: "プロジェクトA");

        tested.Find("input").GetAttribute("value").Should().Be("プロジェクトA");
    }

    [Fact]
    public void 変更したプロジェクト名を親へ通知します()
    {
        List<string> 名前の通知 = [];
        var tested = ダイアログを描画する(onNameChanged: 名前の通知.Add);

        tested.Find("input").Change("プロジェクトB");

        名前の通知.Should().Equal("プロジェクトB");
    }

    [Theory]
    [InlineData("登録")]
    [InlineData("キャンセル")]
    public void 押したボタンに対応する操作を親へ通知します(string ボタン名)
    {
        List<string> 操作の通知 = [];
        var tested = ダイアログを描画する(
            onRegister: () => 操作の通知.Add("登録"),
            onCancel: () => 操作の通知.Add("キャンセル"));

        tested.FindAll("button").Single(it => it.TextContent == ボタン名).Click();

        操作の通知.Should().Equal(ボタン名);
    }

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

    public void Dispose() => context.Dispose();
}
