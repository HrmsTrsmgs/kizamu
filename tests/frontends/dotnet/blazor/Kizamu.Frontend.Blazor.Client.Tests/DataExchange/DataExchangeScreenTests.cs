using System.Collections.Immutable;
using System.Net;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Client.Projects;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static TimeRecords.TimeRecordGatewayMocks;

/// <summary>
/// 画面から行う Word・Excel の入出力と、業務 API への反映を検証します。
/// </summary>
public sealed class DataExchangeScreenTests : IDisposable
{
    /// <summary>Excelダウンロードの画面とJavaScriptの代役を、テスト終了まで保持します。</summary>
    BunitContext? context;

    /// <summary>選んだ形式で空の標準ひな型を取得できることを確認します。</summary>
    /// <param name="形式">ダウンロードするファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[ひな型と本人データのダウンロード 1] MVP後。標準Wordひな型のダウンロードを画面に接続するときに解除します。")]
    public void 形式を選んで標準ひな型をダウンロードすると未記入のファイルを取得できます(string 形式) =>
        Assert.Fail($"{形式}を選んで標準ひな型をダウンロードし、作業記録とプロジェクトの欄があることと、すべて未記入であることを確認します。");

    /// <summary>標準書式で出力されるデータの項目と利用者の範囲を確認します。</summary>
    /// <param name="形式">ダウンロードするファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[ひな型と本人データのダウンロード 3] MVP後。標準Wordで本人のデータを出力する操作を画面に接続するときに解除します。")]
    public void 本人のデータを標準ひな型に出力してダウンロードすると出力内容が本人の全データと一致します(string 形式) =>
        Assert.Fail(
            $"本人と別の利用者に異なる作業記録と登録プロジェクトを用意します。本人として標準の{形式}に出力してダウンロードし、出力した作業記録とプロジェクトが本人の全データと一致することを確認します。");

    /// <summary>標準Excelを画面からダウンロードすると、認証済みの本人の記録と登録プロジェクトが揃うことを確認します。</summary>
    [Fact]
    public async Task 本人のデータを標準Excelでダウンロードすると本人の全作業記録と全登録プロジェクトが入ります()
    {
        var 標準Excelをダウンロード =
            await ArrangeFor本人のデータを標準Excelでダウンロードすると本人の全作業記録と全登録プロジェクトが入ります();

        using var ダウンロード内容 = new MemoryStream(await 標準Excelをダウンロード());

        using var ブック = KizamuDataBook.Open(ダウンロード内容);
        ブック.TimeRecords.Select(it => (it.StartedAt, it.EndedAt, it.ProjectName)).Should().BeEquivalentTo<(DateTime?, DateTime?, string)>(
            [
                (new(2026, 12, 14, 9, 0, 0), new(2026, 12, 14, 10, 0, 0), "開発"),
                (new(2026, 12, 14, 11, 0, 0), null, "")
            ]);
        ブック.Projects.Select(it => (it.Name, it.IsArchived)).Should().BeEquivalentTo<(string, bool?)>(
            [("開発", false), ("資料整理", true)]);
    }

    /// <summary>本人の認証結果で画面を開き、ブラウザーへ渡る内容を受け取れるダウンロード操作を用意します。</summary>
    async Task<Func<Task<byte[]>>> ArrangeFor本人のデータを標準Excelでダウンロードすると本人の全作業記録と全登録プロジェクトが入ります()
    {
        context = new();
        const string 本人の認証結果 = "signed-in-user";
        ArrangeExcel出力に使うサービス(context, 本人の認証結果);
        var tested = await Arrange本人として開いた画面(context, 本人の認証結果);
        return Arrangeブラウザーのダウンロード受け取り(context, tested);
    }

    /// <summary>利用者がアップロードしたひな型で残した欄にだけ出力できることを確認します。</summary>
    /// <param name="形式">アップロードするひな型の形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[ひな型と本人データのダウンロード 5] MVP後。Wordひな型をアップロードして使う出力操作を画面に接続するときに解除します。")]
    public void 不要な欄を削ったひな型をアップロードして出力すると残した欄だけに値が入ります(string 形式) =>
        Assert.Fail(
            $"終了済みの作業記録を用意し、終了日時欄を削除した{形式}ひな型をアップロードします。出力には終了日時欄がなく、残した開始日時欄に値が入ることを確認します。");

    /// <summary>Excelひな型の選択後、出力操作によって残した欄だけに本人の記録が入ることを確認します。</summary>
    [Fact]
    public async Task 終了日時列を削ったExcelひな型を選択して出力すると残した開始日時欄に値が入ります()
    {
        var (tested, ひな型, 選択時のダウンロード, Excelをダウンロード) =
            await ArrangeFor終了日時列を削ったExcelひな型を選択して出力すると残した開始日時欄に値が入ります();

        tested.FindComponent<InputFile>().UploadFiles(ひな型);
        選択時のダウンロード.Invocations.Should().BeEmpty();

        using var ダウンロード内容 = new MemoryStream(await Excelをダウンロード());
        using var ブック = KizamuDataBook.Open(ダウンロード内容, allowMissingTargets: true);
        ブック.TimeRecords.Columns.Select(it => it.Name).Should().Equal("開始日時");
        ブック.TimeRecords.Rows.Select(it => it["開始日時"].Value as object).Should().Contain(new DateTime(2026, 12, 14, 9, 0, 0));
    }

    /// <summary>終了日時列を省いたExcelひな型と本人の画面、ブラウザーへのダウンロード受け取りを用意します。</summary>
    async Task<(IRenderedComponent<Client.App>, InputFileContent, JSRuntimeInvocationHandler, Func<Task<byte[]>>)>
        ArrangeFor終了日時列を削ったExcelひな型を選択して出力すると残した開始日時欄に値が入ります()
    {
        context = new();
        const string 本人の認証結果 = "signed-in-user";
        ArrangeExcel出力に使うサービス(context, 本人の認証結果);
        var tested = await Arrange本人として開いた画面(context, 本人の認証結果);
        const string ファイル名 = "CustomTimeRecordTemplateWithoutEndedAt.xlsx";
        var ひな型 = InputFileContent.CreateFromBinary(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", ファイル名)),
            ファイル名,
            contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var 選択時のダウンロード = context.JSInterop.SetupVoid(
            it => it.Identifier == "downloadFileFromStream",
            isCatchAllHandler: true);
        選択時のダウンロード.SetVoidResult();
        return (tested, ひな型, 選択時のダウンロード, Arrangeブラウザーのダウンロード受け取り(context, tested));
    }

    /// <summary>取り込み方法の初期選択を確認します。</summary>
    /// <param name="形式">取り込むファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[取り込み方法 1] MVP後。Wordを取り込む画面で取り込み方法を選べるようにするときに解除します。")]
    [InlineData("Excel", Skip = "[取り込み方法 2] Excelを取り込む画面で取り込み方法を選べるようにするときに解除します。")]
    public void 取り込みを始めると初期状態では再構築が選ばれています(string 形式) =>
        Assert.Fail($"全項目を書いた{形式}ファイルの取り込みを始め、取り込み方法を選ぶときに再構築が初期選択になっていることを確認します。");

    /// <summary>追記の後に保存済みのデータと取り込んだデータの両方を取得できることを確認します。</summary>
    /// <param name="形式">取り込むファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[取り込み方法 3] MVP後。Wordからの追記を本人のデータの保存へ接続するときに解除します。")]
    [InlineData("Excel", Skip = "[取り込み方法 4] Excelからの追記を本人のデータの保存へ接続するときに解除します。")]
    public void 追記で取り込むと既存データを保持してファイルのデータが加わります(string 形式) =>
        Assert.Fail(
            $"保存済みの作業記録と登録プロジェクトを用意します。それらと異なる記録とプロジェクトを持つ{形式}を追記し、保存後に両方の値と所属を取得できることを確認します。");

    /// <summary>再構築で置き換わる保存範囲が本人の対象データであることを確認します。</summary>
    /// <param name="形式">取り込むファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[取り込み方法 5] MVP後。Wordからの再構築を本人のデータの保存へ接続するときに解除します。")]
    [InlineData("Excel", Skip = "[取り込み方法 6] Excelからの再構築を本人のデータの保存へ接続するときに解除します。")]
    public void 再構築で取り込むと本人の対象データがファイルの内容に置き換わります(string 形式) =>
        Assert.Fail(
            $"本人と別の利用者に別々の作業記録と登録プロジェクトを用意します。本人として既存分と異なる内容の{形式}を再構築で取り込み、保存後に本人はファイルの内容、別の利用者は元の内容を取得できることを確認します。");

    /// <summary>利用する画面と業務 API の組み合わせで、指定した形式の入出力が保存までつながることを確認します。</summary>
    /// <param name="形式">入出力するファイルの形式。</param>
    /// <param name="画面">ファイルを入出力するフロントエンド。</param>
    /// <param name="業務API">画面が接続する業務 API。</param>
    [Theory]
    [InlineData("Excel", "Blazor", "ASP.NET Core", Skip = "[画面と業務APIの接続 1] BlazorとASP.NET CoreでExcelの入出力と保存が接続されたら解除します。")]
    [InlineData("Excel", "Blazor", "Node", Skip = "[画面と業務APIの接続 2] MVP後。BlazorとNodeでExcelの入出力と保存が接続されたら解除します。")]
    [InlineData("Excel", "React", "ASP.NET Core", Skip = "[画面と業務APIの接続 3] MVP後。TypeScriptでExcelの入出力を利用でき、ReactとASP.NET Coreで保存まで接続されたら解除します。")]
    [InlineData("Excel", "React", "Node", Skip = "[画面と業務APIの接続 4] MVP後。TypeScriptでExcelの入出力を利用でき、ReactとNodeで保存まで接続されたら解除します。")]
    [InlineData("Word", "Blazor", "ASP.NET Core", Skip = "[画面と業務APIの接続 5] MVP後。BlazorとASP.NET CoreでWordの入出力と保存が接続されたら解除します。")]
    [InlineData("Word", "Blazor", "Node", Skip = "[画面と業務APIの接続 6] MVP後。BlazorとNodeでWordの入出力と保存が接続されたら解除します。")]
    [InlineData("Word", "React", "ASP.NET Core", Skip = "[画面と業務APIの接続 7] MVP後。TypeScriptでWordの入出力を利用でき、ReactとASP.NET Coreで保存まで接続されたら解除します。")]
    [InlineData("Word", "React", "Node", Skip = "[画面と業務APIの接続 8] MVP後。TypeScriptでWordの入出力を利用でき、ReactとNodeで保存まで接続されたら解除します。")]
    public void 画面と業務APIを組み合わせて指定の形式で本人のデータを往復できます(string 形式, string 画面, string 業務API) =>
        Assert.Fail(
            $"{画面}を{業務API}につなぎ、本人の作業記録とプロジェクトを{形式}に出力します。取り込み後に元の値と所属が保存されることを確認します。");

    /// <summary>ケース内で使った描画環境を解放します。</summary>
    public void Dispose() => context?.Dispose();

    /// <summary>標準ひな型と、認証結果ごとに異なる作業記録および登録プロジェクトを返すサービスを用意します。</summary>
    static void ArrangeExcel出力に使うサービス(BunitContext context, string 本人の認証結果)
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

        var 別の利用者のプロジェクト = new Project("打ち合わせ", "meeting");
        var 別の利用者の記録 = TimeRecord.Start(new(2026, 12, 15, 11, 0, 0, TimeSpan.FromHours(9))).AssignProject(別の利用者のプロジェクト);
        context.Services.AddSingleton(_ => Arrange標準Excelひな型を配信するクライアント());
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(
            token => 一覧を返す記録サービスを用意する(token == 本人の認証結果 ? 本人の記録 : [別の利用者の記録]).Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(
            token => ProjectGatewayMocks.CreateWithListResponse(
                Task.FromResult(token == 本人の認証結果 ? 本人のプロジェクト : [別の利用者のプロジェクト])));
    }

    /// <summary>画面を描画し、認証欄から本人の認証結果を返した状態にします。</summary>
    static async Task<IRenderedComponent<Client.App>> Arrange本人として開いた画面(BunitContext context, string 本人の認証結果)
    {
        context.ComponentFactories.AddStub<AuthenticationControls>();
        context.ComponentFactories.AddStub<ProjectTabs>();
        context.ComponentFactories.AddStub<TimeRecorderView>();
        context.ComponentFactories.AddStub<HealthStatusView>();
        var tested = context.Render<Client.App>();
        var 認証欄 = tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;
        await tested.InvokeAsync(() => 認証欄.Get(it => it.OnCredential).InvokeAsync(本人の認証結果));
        return tested;
    }

    /// <summary>ブラウザーに渡された呼び出しを受け取るダウンロード操作を用意します。</summary>
    static Func<Task<byte[]>> Arrangeブラウザーのダウンロード受け取り(BunitContext context, IRenderedComponent<Client.App> tested)
        => () =>
        {
            var ブラウザーに渡った呼び出し = new TaskCompletionSource<JSRuntimeInvocation>(TaskCreationOptions.RunContinuationsAsynchronously);
            var ダウンロード = context.JSInterop.SetupVoid("downloadFileFromStream", it =>
            {
                ブラウザーに渡った呼び出し.TrySetResult(it);
                return true;
            });
            return Excelをダウンロードする(tested, ブラウザーに渡った呼び出し.Task, ダウンロード);
        };

    /// <summary>静的配信先への要求に、テスト出力に配置された標準ひな型を返します。</summary>
    static HttpClient Arrange標準Excelひな型を配信するクライアント()
    {
        var handler = HttpMessageHandlerMocks.Create();
        handler.RespondWith((request, _) => Task.FromResult(
            request.Method == HttpMethod.Get && request.RequestUri?.AbsolutePath == "/templates/KizamuData.xlsx"
                ? new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StreamContent(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx")))
                }
                : new HttpResponseMessage(HttpStatusCode.NotFound)));
        return new(handler.Object) { BaseAddress = new("http://localhost/") };
    }

    /// <summary>画面の操作でブラウザーへ渡るExcelを、ダウンロード完了を返す前に受け取ります。</summary>
    static async Task<byte[]> Excelをダウンロードする(
        IRenderedComponent<Client.App> tested,
        Task<JSRuntimeInvocation> ブラウザーに渡った呼び出し,
        JSRuntimeInvocationHandler ダウンロード)
    {
        var cancellationToken = Xunit.TestContext.Current.CancellationToken;
        var 操作 = tested.FindAll("button").Should().ContainSingle(
            it => it.TextContent.Contains("Excel", StringComparison.Ordinal)
                && it.TextContent.Contains("ダウンロード", StringComparison.Ordinal)).Which.ClickAsync();

        try
        {
            var 先に完了した処理 = await Task.WhenAny(ブラウザーに渡った呼び出し, 操作).WaitAsync(cancellationToken);
            先に完了した処理.Should().BeSameAs(ブラウザーに渡った呼び出し, "ブラウザーへの受け渡しを開始してから画面の操作が完了するため");
            var 引数 = (await ブラウザーに渡った呼び出し).Arguments;
            引数[0].Should().BeOfType<string>().Which.Should().EndWith(".xlsx");
            var ファイル = 引数[1].Should().BeOfType<DotNetStreamReference>().Which;
            using var 内容 = new MemoryStream();
            await ファイル.Stream.CopyToAsync(内容, cancellationToken);
            return 内容.ToArray();
        }
        finally
        {
            ダウンロード.SetVoidResult();
            await 操作.WaitAsync(cancellationToken);
        }
    }
}
