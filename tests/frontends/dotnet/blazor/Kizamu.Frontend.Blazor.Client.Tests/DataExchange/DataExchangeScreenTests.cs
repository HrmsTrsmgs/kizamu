using System.Collections.Immutable;
using AngleSharp.Html.Dom;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Kizamu.Frontend.Blazor.Client.Health;
using Kizamu.Frontend.Blazor.Client.Projects;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.DataExchange;
using Kizamu.Frontend.Blazor.Presentation.Projects;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static TimeRecords.TimeRecordGatewayMocks;
using static ExcelExportTestSupport;
using static ExcelImportTestSupport;

/// <summary>
/// 画面から行う Word・Excel の入出力と、業務 API への反映を検証します。
/// </summary>
public sealed class DataExchangeScreenTests : IDisposable
{
    /// <summary>取り込みに使う記入例のファイル名です。</summary>
    const string 取り込み記入例ファイル名 = "KizamuDataSample.xlsx";

    /// <summary>テストで本人として開くログイン画面の認証結果です。</summary>
    const string 本人の認証結果 = "signed-in-user";

    /// <summary>Excelダウンロードの画面とJavaScriptの代役を、テスト終了まで保持します。</summary>
    readonly BunitContext context = new();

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

    /// <summary>ログインした本人のセッションが標準Excel出力につながることを確認します。</summary>
    [Fact]
    public async Task 本人としてログインすると標準Excelに本人の作業記録を出力できます()
    {
        var 標準Excelをダウンロード =
            await ArrangeFor本人としてログインすると標準Excelに本人の作業記録を出力できます();

        using var ダウンロード内容 = new MemoryStream(await 標準Excelをダウンロード());

        using var ブック = KizamuDataBook.Open(ダウンロード内容);
        ブック.TimeRecords.Select(it => it.StartedAt).Should().Equal(new DateTime(2026, 12, 14, 9, 0, 0));
        ブック.Projects.Select(it => it.Name).Should().Equal("開発");
    }

    /// <summary>本人の認証結果で画面を開き、ブラウザーへ渡る内容を受け取れるダウンロード操作を用意します。</summary>
    async Task<Func<Task<byte[]>>> ArrangeFor本人としてログインすると標準Excelに本人の作業記録を出力できます()
    {
        var tested = await Arrange本人として開いた画面();
        return Arrangeブラウザーのダウンロード受け取り(context, tested);
    }

    /// <summary>利用者がアップロードしたひな型で残した欄にだけ出力できることを確認します。</summary>
    /// <param name="形式">アップロードするひな型の形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[ひな型と本人データのダウンロード 5] MVP後。Wordひな型をアップロードして使う出力操作を画面に接続するときに解除します。")]
    public void 不要な欄を削ったひな型をアップロードして出力すると残した欄だけに値が入ります(string 形式) =>
        Assert.Fail(
            $"終了済みの作業記録を用意し、終了日時欄を削除した{形式}ひな型をアップロードします。出力には終了日時欄がなく、残した開始日時欄に値が入ることを確認します。");

    /// <summary>ひな型の選択操作と出力操作が画面から出力モデルへつながることを確認します。</summary>
    [Fact]
    public async Task Excelひな型を選択してから出力すると選択したひな型が使われます()
    {
        var (tested, ひな型, 選択時のダウンロード, Excelをダウンロード) =
            await ArrangeForExcelひな型を選択してから出力すると選択したひな型が使われます();

        Excelファイルを選択する(tested, "出力に使うExcelひな型", ひな型);
        選択時のダウンロード.Invocations.Should().BeEmpty();

        using var ダウンロード内容 = new MemoryStream(await Excelをダウンロード());
        using var ブック = KizamuDataBook.Open(ダウンロード内容, allowMissingTargets: true);
        ブック.TimeRecords.Columns.Select(it => it.Name).Should().Equal("開始日時");
    }

    /// <summary>終了日時列を省いたExcelひな型と本人の画面、ブラウザーへのダウンロード受け取りを用意します。</summary>
    async Task<(IRenderedComponent<Client.App>, InputFileContent, JSRuntimeInvocationHandler, Func<Task<byte[]>>)>
        ArrangeForExcelひな型を選択してから出力すると選択したひな型が使われます()
    {
        var tested = await Arrange本人として開いた画面();
        var ひな型 = ArrangeExcelファイル("CustomTimeRecordTemplateWithoutEndedAt.xlsx");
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
    public void 取り込みを始めると初期状態では再構築が選ばれています(string 形式) =>
        Assert.Fail($"全項目を書いた{形式}ファイルの取り込みを始め、取り込み方法を選ぶときに再構築が初期選択になっていることを確認します。");

    /// <summary>本人がExcelの取り込みを始めたとき、取り込み方法の選択肢に再構築と追記があり、再構築が初期選択になっていることを確認します。</summary>
    [Fact]
    public async Task Excelの取り込みを始めると初期状態では再構築が選ばれています()
    {
        var (tested, 取り込みファイル) = await Arrange取り込み先が未登録の本人画面とExcel();

        Excelファイルを選択する(tested, "取り込むExcelファイル", 取り込みファイル);

        var 再構築 = ラベルの付いた入力欄(tested, "再構築");
        var 追記 = ラベルの付いた入力欄(tested, "追記");
        再構築.Name.Should().NotBeNullOrWhiteSpace();
        var 取り込み方法 =
            from input in tested.FindAll("input[type=radio]").OfType<IHtmlInputElement>()
            where input.Name == 再構築.Name && input.Form == 再構築.Form
            select input;
        取り込み方法.Should().HaveCount(2).And.Contain(再構築).And.Contain(追記);
        再構築.IsChecked.Should().BeTrue();
        追記.IsChecked.Should().BeFalse();
    }

    /// <summary>保存先が未登録のとき、ファイルと追記を選んでも取り込みボタンを表示しないことを確認します。</summary>
    [Fact(Skip = "保存先が未登録の画面表示をRedから確認するときに解除します。")]
    public async Task 取り込み先が未登録ならExcelを選んでも取り込みボタンは表示されません()
    {
        var (tested, 取り込みファイル) = await Arrange取り込み先が未登録の本人画面とExcel();

        Excelファイルを選択する(tested, "取り込むExcelファイル", 取り込みファイル);
        var 追記 = ラベルの付いた入力欄(tested, "追記");
        追記.Change(追記.Value);

        tested.FindAll("button").Where(it => it.TextContent.Trim() == "Excelを取り込む").Should().BeEmpty();
    }

    /// <summary>取り込み方法の切り替えに選択表示が両方向で追従することを確認します。</summary>
    [Fact(Skip = "取り込み方法の切り替え表示をRedから確認するときに解除します。")]
    public async Task 取り込み方法を追記と再構築に切り替えると選択表示が変わります()
    {
        var tested = await Arrange本人として開いた画面();

        var 追記 = ラベルの付いた入力欄(tested, "追記");
        追記.Change(追記.Value);

        ラベルの付いた入力欄(tested, "追記").IsChecked.Should().BeTrue();
        ラベルの付いた入力欄(tested, "再構築").IsChecked.Should().BeFalse();

        var 再構築 = ラベルの付いた入力欄(tested, "再構築");
        再構築.Change(再構築.Value);

        ラベルの付いた入力欄(tested, "再構築").IsChecked.Should().BeTrue();
        ラベルの付いた入力欄(tested, "追記").IsChecked.Should().BeFalse();
    }

    /// <summary>追記の選択とファイル入力が、取り込みボタンの操作可否の表示につながることを確認します。</summary>
    [Fact(Skip = "追記の実行可否と画面の接続をRedから確認するときに解除します。")]
    public async Task 追記を選んでExcelファイルを選択すると取り込みボタンを操作できます()
    {
        var (tested, 取り込みファイル, _) = await Arrange取り込みを行う画面();

        var 追記 = ラベルの付いた入力欄(tested, "追記");
        追記.Change(追記.Value);

        取り込みボタン(tested).HasAttribute("disabled").Should().BeTrue();

        Excelファイルを選択する(tested, "取り込むExcelファイル", 取り込みファイル);

        取り込みボタン(tested).HasAttribute("disabled").Should().BeFalse();
    }

    /// <summary>再構築への切り替えで取り込みを開始できず、保存要求も送らないことを確認します。</summary>
    [Fact(Skip = "再構築への切り替え時の操作可否をRedから確認するときに解除します。")]
    public async Task Excelと追記を選んでから再構築に切り替えると取り込みはできません()
    {
        var (tested, 保存要求) = await Arrange追記可能な取り込み画面();
        var 再構築 = ラベルの付いた入力欄(tested, "再構築");
        再構築.Change(再構築.Value);

        取り込みボタン(tested).HasAttribute("disabled").Should().BeTrue();
        保存要求.Should().BeEmpty();
    }

    /// <summary>追記ボタンから選んだExcelの内容がログインした本人の追記操作につながることを確認します。</summary>
    [Fact(Skip = "選択ファイルの本人への追記をRedから確認するときに解除します。")]
    public async Task Excelを追記で取り込むと本人の保存先に選んだファイルの内容を渡します()
    {
        var (tested, 保存要求) =
            await Arrange追記可能な取り込み画面();

        保存要求.Should().BeEmpty();
        await 取り込みボタン(tested).ClickAsync();

        var (プロジェクト一覧, 作業記録一覧) = 保存要求.Single();
        プロジェクト一覧.Select(it => it.Name).Should().Contain("資料作成");
        作業記録一覧.Select(it => it.StartedAt).Should().Contain(
            new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
    }

    /// <summary>再ログイン後に取り込み方法が初期化されることを確認します。</summary>
    [Fact(Skip = "再ログイン時の取り込み方法の初期化をRedから確認するときに解除します。")]
    public async Task 再ログインすると取り込み方法が初期化されます()
    {
        var (tested, ファイル, _, _) = await Arrange再ログイン前の取り込み選択();
        await 再ログインする(tested);

        ラベルの付いた入力欄(tested, "再構築").IsChecked.Should().BeTrue();
        Excelファイルを選択する(tested, "取り込むExcelファイル", ファイル);
        取り込みボタン(tested).HasAttribute("disabled").Should().BeTrue();
    }

    /// <summary>再ログイン後に選択したファイルが初期化されることを確認します。</summary>
    [Fact(Skip = "再ログイン時のファイル選択の初期化をRedから確認するときに解除します。")]
    public async Task 再ログインすると取り込みファイルが初期化されます()
    {
        var (tested, _, _, _) = await Arrange再ログイン前の取り込み選択();
        await 再ログインする(tested);

        var 追記 = ラベルの付いた入力欄(tested, "追記");
        追記.Change(追記.Value);
        取り込みボタン(tested).HasAttribute("disabled").Should().BeTrue();
    }

    /// <summary>再ログイン後の追記が新しい本人の保存先に渡ることを確認します。</summary>
    [Fact(Skip = "再ログイン後の本人への追記をRedから確認するときに解除します。")]
    public async Task 再ログインすると新しい本人の保存先に追記します()
    {
        var (tested, ファイル, 最初の要求, 次の要求) = await Arrange再ログイン前の取り込み選択();
        await 再ログインする(tested);

        var 追記 = ラベルの付いた入力欄(tested, "追記");
        追記.Change(追記.Value);
        Excelファイルを選択する(tested, "取り込むExcelファイル", ファイル);
        await 取り込みボタン(tested).ClickAsync();
        最初の要求.Should().BeEmpty();
        次の要求.Should().ContainSingle();
    }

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
    public void Dispose() => context.Dispose();

    /// <summary>最初の本人でファイルと追記を選択し、取り込み可能な画面を用意します。</summary>
    /// <returns>画面、ファイルと各本人の要求一覧。</returns>
    async Task<(IRenderedComponent<Client.App> Tested, InputFileContent File,
        List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> First,
        List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> Next)> Arrange再ログイン前の取り込み選択()
    {
        var (tested, ファイル, 最初の要求, 次の要求) = await Arrange再ログイン用の本人画面();
        追記可能にする(tested, ファイル);
        return (tested, ファイル, 最初の要求, 次の要求);
    }

    /// <summary>サインアウトして次の本人としてログインします。</summary>
    /// <param name="tested">操作する画面。</param>
    static async Task 再ログインする(IRenderedComponent<Client.App> tested)
    {
        var 認証欄 = tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;
        await tested.InvokeAsync(() => 認証欄.Get(it => it.OnSignOut).InvokeAsync());
        認証欄 = tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;
        await tested.InvokeAsync(() => 認証欄.Get(it => it.OnCredential).InvokeAsync("next-user"));
    }
    /// <summary>認証結果ごとに別の保存先を用意し、最初の本人として画面を開きます。</summary>
    /// <returns>画面、記入例Excelとそれぞれの本人の追記要求一覧。</returns>
    async Task<(IRenderedComponent<Client.App> Tested, InputFileContent File,
        List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> First,
        List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> Next)>
        Arrange再ログイン用の本人画面()
    {
        var (firstGateway, firstRequests) = Arrange追記要求の受け取り();
        var (nextGateway, nextRequests) = Arrange追記要求の受け取り();
        context.Services.AddSingleton<Func<string, IDataImportGateway>>(
            token => token switch { 本人の認証結果 => firstGateway, "next-user" => nextGateway, _ => throw new InvalidOperationException() });
        return (await Arrange本人として開いた画面(), ArrangeExcelファイル(取り込み記入例ファイル名), firstRequests, nextRequests);
    }

    /// <summary>ファイルと追記を選び、取り込み可能な画面と保存要求の受け取りを用意します。</summary>
    /// <returns>画面と本人への追記要求の一覧。</returns>
    async Task<(IRenderedComponent<Client.App> Tested,
        List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> Requests)> Arrange追記可能な取り込み画面()
    {
        var (tested, ファイル, 保存要求) = await Arrange取り込みを行う画面();
        追記可能にする(tested, ファイル);
        return (tested, 保存要求);
    }
    /// <summary>取り込み先の gateway を登録せず、本人の画面と全項目のある記入例Excelを用意します。</summary>
    /// <returns>本人として開いた画面と取り込み用Excelファイル。</returns>
    async Task<(IRenderedComponent<Client.App>, InputFileContent)> Arrange取り込み先が未登録の本人画面とExcel()
        => (await Arrange本人として開いた画面(), ArrangeExcelファイル(取り込み記入例ファイル名));

    /// <summary>記入例のExcelと本人の追記要求を観測できる保存サービスを用意し、本人としてログインした画面を開きます。</summary>
    /// <returns>本人の画面、選ぶExcel、本人の追記操作に渡されたプロジェクトと作業記録の組を呼び出しごとに保持する一覧。</returns>
    async Task<(IRenderedComponent<Client.App> Tested, InputFileContent File,
        List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> Requests)>
        Arrange取り込みを行う画面()
    {
        var (gateway, 保存要求) = Arrange追記要求の受け取り();
        context.Services.AddSingleton<Func<string, IDataImportGateway>>(
            token => token == 本人の認証結果 ? gateway : throw new InvalidOperationException());
        return (await Arrange本人として開いた画面(), ArrangeExcelファイル(取り込み記入例ファイル名), 保存要求);
    }

    /// <summary>ファイルと追記を選択し、取り込み可能な状態を確認します。</summary>
    /// <param name="tested">操作する画面。</param>
    /// <param name="ファイル">選択するExcelファイル。</param>
    static void 追記可能にする(IRenderedComponent<Client.App> tested, InputFileContent ファイル)
    {
        Excelファイルを選択する(tested, "取り込むExcelファイル", ファイル);
        var 追記 = ラベルの付いた入力欄(tested, "追記");
        追記.Change(追記.Value);
        取り込みボタン(tested).HasAttribute("disabled").Should().BeFalse();
    }

    /// <summary>画面の取り込みボタンを取得します。</summary>
    /// <param name="tested">対象の画面。</param>
    /// <returns>操作に対応する唯一のボタン。</returns>
    static AngleSharp.Dom.IElement 取り込みボタン(IRenderedComponent<Client.App> tested) =>
        tested.FindAll("button").Single(
            it => it.TextContent.Trim() == "Excelを取り込む");

    /// <summary>テストデータのExcelをブラウザーのファイル選択に渡せる形で用意します。</summary>
    /// <param name="ファイル名">テストデータのファイル名。</param>
    /// <returns>指定したExcelファイルを表すファイル選択用データ。</returns>
    static InputFileContent ArrangeExcelファイル(string ファイル名) =>
        InputFileContent.CreateFromBinary(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", ファイル名)),
            ファイル名,
            contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

    /// <summary>標準ひな型と、認証結果ごとに異なる作業記録および登録プロジェクトを返すサービスを用意します。</summary>
    /// <param name="context">サービスを登録する描画環境。</param>
    /// <param name="本人の認証結果">本人のデータを取得するための認証結果。</param>
    static void Arrange本人の画面に使うサービス(BunitContext context, string 本人の認証結果)
    {
        const string 開発ID = "development";
        var 開始日時 = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.FromHours(9));
        var 記録の所属先 = new Project(開発ID, 開発ID);
        ImmutableArray<TimeRecord> 本人の記録 =
            [TimeRecord.Start(開始日時).AssignProject(記録の所属先).End(開始日時.AddHours(1))];
        ImmutableArray<Project> 本人のプロジェクト = [new("開発", 開発ID)];

        var 別の利用者のプロジェクト = new Project("打ち合わせ", "meeting");
        var 別の利用者の記録 = TimeRecord.Start(new(2026, 12, 15, 11, 0, 0, TimeSpan.FromHours(9))).AssignProject(別の利用者のプロジェクト);
        context.Services.AddSingleton(_ => Arrange標準Excelひな型を配信するクライアント(HttpMessageHandlerMocks.Create()));
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(
            token => 一覧を返す記録サービスを用意する(token == 本人の認証結果 ? 本人の記録 : [別の利用者の記録]).Object);
        context.Services.AddSingleton<Func<string, IProjectGateway>>(
            token => ProjectGatewayMocks.CreateWithListResponse(
                Task.FromResult(token == 本人の認証結果 ? 本人のプロジェクト : [別の利用者のプロジェクト])));
    }

    /// <summary>画面で使うサービスを用意し、本人の認証結果で画面を開きます。</summary>
    /// <returns>本人の認証結果を渡す操作が完了した画面。</returns>
    async Task<IRenderedComponent<Client.App>> Arrange本人として開いた画面()
    {
        Arrange本人の画面に使うサービス(context, 本人の認証結果);
        context.ComponentFactories.AddStub<AuthenticationControls>();
        context.ComponentFactories.AddStub<ProjectTabs>();
        context.ComponentFactories.AddStub<TimeRecorderView>();
        context.ComponentFactories.AddStub<HealthStatusView>();
        var tested = context.Render<Client.App>();
        var 認証欄 = tested.FindComponent<Stub<AuthenticationControls>>().Instance.Parameters;
        await tested.InvokeAsync(() => 認証欄.Get(it => it.OnCredential).InvokeAsync(本人の認証結果));
        return tested;
    }

    /// <summary>画面のラベルが指すファイル入力欄から、指定したExcelを選びます。</summary>
    /// <param name="tested">操作する画面。</param>
    /// <param name="ラベル">ファイル入力欄を内包するラベルの表示文字列。</param>
    /// <param name="ファイル">選択するExcelファイル。</param>
    static void Excelファイルを選択する(IRenderedComponent<Client.App> tested, string ラベル, InputFileContent ファイル)
    {
        var 入力欄 = ラベルの付いた入力欄(tested, ラベル);
        入力欄.Type.Should().Be("file");
        tested.FindComponents<InputFile>().Single(
            it => it.Find("input").Id == 入力欄.Id).UploadFiles(ファイル);
    }

    /// <summary>画面に表示されるラベルが一意で、その中の入力欄も一意であることを確認して取得します。</summary>
    /// <param name="tested">対象の画面。</param>
    /// <param name="ラベル">入力欄を内包するラベルの表示文字列。</param>
    /// <returns>ラベルに内包された入力欄。</returns>
    static IHtmlInputElement ラベルの付いた入力欄(IRenderedComponent<Client.App> tested, string ラベル)
    {
        var label = tested.FindAll("label").OfType<IHtmlLabelElement>().Single(
            it => it.TextContent.Trim() == ラベル);
        return label.QuerySelectorAll("input").OfType<IHtmlInputElement>().Single();
    }

    /// <summary>画面のExcel出力ボタンから、ブラウザーに渡されるファイルを受け取る操作を用意します。</summary>
    static Func<Task<byte[]>> Arrangeブラウザーのダウンロード受け取り(BunitContext context, IRenderedComponent<Client.App> tested)
        => async () =>
        {
            var (_, content) = await Excelをダウンロードする(
                context.JSInterop,
                () => tested.FindAll("button").Single(
                    it => it.TextContent.Contains("Excel", StringComparison.Ordinal)
                        && it.TextContent.Contains("ダウンロード", StringComparison.Ordinal)).ClickAsync());
            return content;
        };
}
