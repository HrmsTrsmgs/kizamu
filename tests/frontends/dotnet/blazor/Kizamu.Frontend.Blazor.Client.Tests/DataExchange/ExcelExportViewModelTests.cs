using System.Collections.Immutable;
using AwesomeAssertions;
using Bunit;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.DataExchange;
using Kizamu.Frontend.Blazor.Presentation;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.AspNetCore.Components.Forms;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static TimeRecords.TimeRecordGatewayMocks;
using static ExcelExportTestSupport;

/// <summary>Excel出力時のひな型選択とダウンロード操作を検証します。</summary>
public sealed class ExcelExportViewModelTests : IDisposable
{
    /// <summary>保存先へ渡った呼び出しを画面の描画なしで検証するためのJavaScriptの代役です。</summary>
    readonly BunitJSInterop js = new();

    /// <summary>標準Excelひな型に対するHTTP要求を記録するハンドラーです。</summary>
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();

    /// <summary>出力に使う標準ひな型を取得するクライアントです。</summary>
    readonly HttpClient http;

    /// <summary>各ケースで操作するExcel出力モデルです。</summary>
    readonly ExcelExportViewModel tested;

    /// <summary>標準ひな型の応答と、出力モデルを各ケースで用意します。</summary>
    public ExcelExportViewModelTests()
    {
        http = Arrange標準Excelひな型を配信するクライアント(handler);
        tested = new(http, js.JSRuntime);
    }

    /// <summary>ひな型の選択だけではダウンロードが始まらないことを検証します。</summary>
    [Fact]
    public void Excelひな型を選択しただけではダウンロードしません()
    {
        var ひな型 = Arrange終了日時列を省いたひな型();

        tested.SelectTemplate(ひな型);

        js.Invocations.Should().BeEmpty();
    }

    /// <summary>標準ひな型と本人のデータが出力処理へ渡ることを確認します。</summary>
    [Fact]
    public async Task ひな型を選択せずに出力すると標準Excelに本人の記録とプロジェクトが入ります()
    {
        var session = Arrange本人のセッション();

        var (ファイル名, 内容) = await Excelをダウンロードする(js, () => tested.DownloadAsync(session));

        ファイル名.Should().Be("KizamuData.xlsx");
        using var stream = new MemoryStream(内容);
        using var ブック = KizamuDataBook.Open(stream);
        ブック.TimeRecords.Select(it => (it.StartedAt, it.EndedAt, it.ProjectName)).Should().BeEquivalentTo<(DateTime?, DateTime?, string)>(
            [
                (new(2026, 12, 14, 9, 0, 0), new(2026, 12, 14, 10, 0, 0), "開発"),
                (new(2026, 12, 14, 11, 0, 0), null, "")
            ]);
        ブック.Projects.Select(it => (it.Name, it.IsArchived)).Should().BeEquivalentTo<(string, bool?)>(
            [("開発", false), ("資料整理", true)]);
        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/templates/KizamuData.xlsx", null, Times.Once());
    }

    /// <summary>選択したひな型で残した列にだけ本人の記録を出力することを確認します。</summary>
    [Fact]
    public async Task 終了日時列を省いたExcelひな型を選択して出力すると開始日時欄に値が入ります()
    {
        var session = Arrange本人のセッション();
        var ひな型 = Arrange終了日時列を省いたひな型();

        tested.SelectTemplate(ひな型);
        var (_, 内容) = await Excelをダウンロードする(js, () => tested.DownloadAsync(session));

        using var stream = new MemoryStream(内容);
        using var ブック = KizamuDataBook.Open(stream, allowMissingTargets: true);
        ブック.TimeRecords.Columns.Select(it => it.Name).Should().Equal("開始日時");
        ブック.TimeRecords.Rows.Select(it => it["開始日時"].Value as object).Should().Contain(new DateTime(2026, 12, 14, 9, 0, 0));
        handler.ShouldHaveReceivedOnlyRequests(HttpMethod.Get, "/templates/KizamuData.xlsx", null, Times.Never());
    }

    /// <summary>このケースで使ったHTTPクライアントを解放します。</summary>
    public void Dispose() => http.Dispose();

    /// <summary>終了済みと進行中の本人の記録、および未使用のアーカイブ済みプロジェクトを返すセッションを作ります。</summary>
    static RecordingViewSession Arrange本人のセッション()
    {
        const string 開発ID = "development";
        var 開始日時 = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.FromHours(9));
        var 記録の所属先 = new Project(開発ID, 開発ID);
        ImmutableArray<TimeRecord> 本人の記録 =
            [
                TimeRecord.Start(開始日時).AssignProject(記録の所属先).End(開始日時.AddHours(1)),
                TimeRecord.Start(開始日時.AddHours(2))
            ];
        ImmutableArray<Project> 本人のプロジェクト =
            [new("開発", 開発ID), new("資料整理", "filing") { IsArchived = true }];
        return new(
            一覧を返す記録サービスを用意する(本人の記録).Object,
            ProjectGatewayMocks.CreateWithListResponse(Task.FromResult(本人のプロジェクト)));
    }

    /// <summary>終了日時列を省いたひな型をブラウザーのファイルとして用意します。</summary>
    static IBrowserFile Arrange終了日時列を省いたひな型()
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "CustomTimeRecordTemplateWithoutEndedAt.xlsx"));
        var file = new Mock<IBrowserFile>();
        file.SetupGet(it => it.Size).Returns(bytes.LongLength);
        file.Setup(it => it.OpenReadStream(bytes.LongLength, default)).Returns(() => new MemoryStream(bytes));
        return file.Object;
    }
}
