using AngleSharp.Html.Dom;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Client.Projects;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static TimeRecords.TimeRecordGatewayMocks;
using static ExcelExportTestSupport;

/// <summary>Excel出力モデルとHTTPおよびブラウザーのファイル受け渡しの画面接続を検証します。</summary>
public sealed class ExcelExportConnectionTests : IDisposable
{
    /// <summary>画面を描画してブラウザーの出力を受け取る環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>静的配信先へのHTTP要求を記録するハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();

    /// <summary>標準Excelを配信するHTTPクライアントです。</summary>
    readonly HttpClient http;

    /// <summary>標準ひな型を返す応答とログイン済み画面を開くためのサービスをケースごとに準備します。</summary>
    public ExcelExportConnectionTests()
    {
        http = Arrange標準Excelひな型を配信するクライアント(handler);
        context.Services.AddSingleton(http);
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(_ => 一覧を返す記録サービスを用意する([]).Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(_ => ProjectGatewayMocks.Create());
        context.ComponentFactories.AddStub<AuthenticationControls>();
        context.ComponentFactories.AddStub<ProjectTabs>();
        context.ComponentFactories.AddStub<TimeRecorderView>();
        context.ComponentFactories.AddStub<HealthStatusView>();
    }

    /// <summary>選択したひな型がない場合の標準ひな型の取得経路と要求回数を確認します。</summary>
    [Fact(Skip = "[Excel出力画面接続 1] 標準ひな型のHTTP取得を新しい出力モデルへ接続するときに解除します。")]
    public async Task ひな型を指定せずに出力すると標準Excelの配信先に一度だけ要求します()
    {
        var tested = await Arrange本人として開いた画面();

        await Excelをダウンロードする(context.JSInterop, () => 出力ボタンを押す(tested));

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/templates/KizamuData.xlsx", null, Times.Once());
    }

    /// <summary>指定ひな型の選択が標準ひな型のHTTP取得を省くことにつながるか確認します。</summary>
    [Fact(Skip = "[Excel出力画面接続 2] 指定ひな型への出力を新しい出力モデルに接続するときに解除します。")]
    public async Task Excelひな型を選んで出力すると標準Excelの配信先に要求しません()
    {
        var tested = await Arrange指定ひな型を選んだ画面();

        await Excelをダウンロードする(context.JSInterop, () => 出力ボタンを押す(tested));

        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/templates/KizamuData.xlsx", null, Times.Never());
    }

    /// <summary>出力先のファイル名が画面からブラウザーのファイル保存へ渡ることを確認します。</summary>
    [Fact(Skip = "[Excel出力画面接続 3] 出力モデルからブラウザーのダウンロード操作を接続するときに解除します。")]
    public async Task Excel出力はKizamuDataのExcelファイル名でブラウザーへ渡します()
    {
        var tested = await Arrange本人として開いた画面();

        var (ファイル名, _) = await Excelをダウンロードする(context.JSInterop, () => 出力ボタンを押す(tested));

        ファイル名.Should().Be("KizamuData.xlsx");
    }

    /// <summary>描画環境とHTTPクライアントを破棄します。</summary>
    public void Dispose()
    {
        context.Dispose();
        http.Dispose();
    }

    /// <summary>本人のログイン操作を行い、ダウンロードを操作できる画面を用意します。</summary>
    /// <returns>認証結果を渡す操作が完了した画面。</returns>
    async Task<IRenderedComponent<Client.App>> Arrange本人として開いた画面()
    {
        var tested = context.Render<Client.App>();
        var 認証欄 = tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;
        await tested.InvokeAsync(() => 認証欄.Get(it => it.OnCredential).InvokeAsync("signed-in-user"));
        return tested;
    }

    /// <summary>本人として画面を開き、出力に使うExcelの入力欄で終了日時のないひな型を選びます。</summary>
    /// <returns>出力に使うひな型が選ばれた画面。</returns>
    async Task<IRenderedComponent<Client.App>> Arrange指定ひな型を選んだ画面()
    {
        var tested = await Arrange本人として開いた画面();
        var label = tested.FindAll("label").OfType<IHtmlLabelElement>().Should().ContainSingle(
            it => it.TextContent.Trim() == "出力に使うExcelひな型").Which;
        var input = label.QuerySelectorAll("input").OfType<IHtmlInputElement>().Should().ContainSingle().Which;
        const string fileName = "CustomTimeRecordTemplateWithoutEndedAt.xlsx";
        var file = InputFileContent.CreateFromBinary(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", fileName)),
            fileName,
            contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        tested.FindComponents<InputFile>().Should().ContainSingle(
            it => it.Find("input").Id == input.Id).Which.UploadFiles(file);
        return tested;
    }

    /// <summary>画面の本人データのExcel出力ボタンを操作します。</summary>
    /// <param name="tested">対象の画面。</param>
    /// <returns>出力操作が完了したことを示すタスク。</returns>
    static Task 出力ボタンを押す(IRenderedComponent<Client.App> tested) =>
        tested.FindAll("button").Should().ContainSingle(
            it => it.TextContent.Contains("Excel", StringComparison.Ordinal)
                && it.TextContent.Contains("ダウンロード", StringComparison.Ordinal)).Which.ClickAsync();
}
