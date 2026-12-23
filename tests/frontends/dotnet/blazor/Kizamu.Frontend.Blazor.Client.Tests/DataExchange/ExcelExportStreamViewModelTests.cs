using System.Collections.Immutable;
using AwesomeAssertions;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.DataExchange;
using Kizamu.Frontend.Blazor.Presentation;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static TimeRecords.TimeRecordGatewayMocks;
using static ExcelStreamTestSupport;
using static Kizamu.TestSupport.TestCancellation;

/// <summary>画面やHTTP、JavaScriptに依存しないExcel出力モデルの入力と出力の契約を検証します。</summary>
public sealed class ExcelExportStreamViewModelTests
{
    /// <summary>出力モデルが標準ひな型として開いたストリームの一覧です。</summary>
    readonly List<Stream> 標準入力;

    /// <summary>出力先に読み取りを依頼した時点のファイル名を保持します。</summary>
    readonly List<string> 出力開始要求 = [];

    /// <summary>受け手が完了した出力のファイル名と内容を保持します。</summary>
    readonly List<(string FileName, byte[] Content)> 出力要求 = [];

    /// <summary>出力する記録とプロジェクトを取得する本人のセッションです。</summary>
    readonly RecordingViewSession session = Arrange本人のセッション();

    /// <summary>各ケースで操作するExcel出力モデルです。</summary>
    readonly ExcelExportViewModel tested;

    /// <summary>標準Excelの取得と出力の受け手を用意します。</summary>
    public ExcelExportStreamViewModelTests()
    {
        var (開く, 開いた入力) = Arrange標準Excel();
        標準入力 = 開いた入力;
        tested = new(() => Task.FromResult(開く()), SaveAsync);
    }

    /// <summary>ひな型の選択だけでは出力が始まらないことを確認します。</summary>
    [Fact]
    public void Excelひな型の入力を指定しただけでは出力しません()
    {
        var (開く, _) = Arrange指定Excel();

        tested.SelectTemplate(開く);

        出力開始要求.Should().BeEmpty();
    }

    /// <summary>標準ひな型に本人の記録と登録プロジェクトを出力する契約を確認します。</summary>
    [Fact]
    public async Task ひな型を指定せずに出力すると標準Excelに本人の記録とプロジェクトが入ります()
    {
        await tested.DownloadAsync(session);

        標準入力.Should().ContainSingle();
        var (ファイル名, 内容) = 出力要求.Should().ContainSingle().Which;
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
    }

    /// <summary>指定ひな型で残した列に本人の記録を入れ、標準ひな型を取得しないことを確認します。</summary>
    [Fact]
    public async Task 終了日時列を省いたExcelひな型の入力を指定して出力すると開始日時欄に値が入ります()
    {
        Arrangeひな型を選択した状態();

        await tested.DownloadAsync(session);

        var (_, 内容) = 出力要求.Should().ContainSingle().Which;
        using var stream = new MemoryStream(内容);
        using var ブック = KizamuDataBook.Open(stream, allowMissingTargets: true);
        ブック.TimeRecords.Columns.Select(it => it.Name).Should().Equal("開始日時");
        ブック.TimeRecords.Rows.Select(it => it["開始日時"].Value as object).Should().Contain(new DateTime(2026, 12, 14, 9, 0, 0));
        標準入力.Should().BeEmpty();
    }

    /// <summary>ひな型を指定した時点では入力をまだ開かないことを確認します。</summary>
    [Fact]
    public void Excelひな型の入力を指定しただけではストリームを開きません()
    {
        var (開く, 開いた入力) = Arrange指定Excel();

        tested.SelectTemplate(開く);

        開いた入力.Should().BeEmpty();
    }

    /// <summary>位置を変更できない指定ひな型の入力が出力時に開かれることを確認します。</summary>
    [Fact]
    public async Task 位置を変更できないExcelひな型を指定して出力すると指定入力を開きます()
    {
        var 開いた入力 = Arrangeひな型を選択した状態(forwardOnly: true);

        await tested.DownloadAsync(session);

        開いた入力.Should().ContainSingle();
    }

    /// <summary>位置を変更できない指定ひな型の列構成が出力に反映されることを確認します。</summary>
    [Fact]
    public async Task 位置を変更できないExcelひな型を指定して出力すると指定ひな型の列が残ります()
    {
        Arrangeひな型を選択した状態(forwardOnly: true);

        await tested.DownloadAsync(session);

        var (_, 内容) = 出力要求.Should().ContainSingle().Which;
        using var stream = new MemoryStream(内容);
        using var ブック = KizamuDataBook.Open(stream, allowMissingTargets: true);
        ブック.TimeRecords.Columns.Select(it => it.Name).Should().Equal("開始日時");
    }

    /// <summary>読み取り位置を移動できないひな型からもExcelを出力できることを確認します。</summary>
    [Fact]
    public async Task 位置を戻せないExcelひな型の入力からも出力できます()
    {
        Arrangeひな型を選択した状態(forwardOnly: true);

        await tested.DownloadAsync(session);

        var (_, 内容) = 出力要求.Should().ContainSingle().Which;
        using var stream = new MemoryStream(内容);
        using var ブック = KizamuDataBook.Open(stream, allowMissingTargets: true);
        ブック.TimeRecords.Rows.Select(it => it["開始日時"].Value as object).Should().Contain(new DateTime(2026, 12, 14, 9, 0, 0));
    }

    /// <summary>標準ひな型からの出力が完了したら取得した入力を閉じることを確認します。</summary>
    [Fact]
    public async Task 標準Excelへの出力が完了すると出力モデルが開いた入力は閉じられます()
    {
        await tested.DownloadAsync(session);

        標準入力.Should().ContainSingle().Which.CanRead.Should().BeFalse();
    }

    /// <summary>指定ひな型からの出力が完了したら開いた入力を閉じることを確認します。</summary>
    [Fact]
    public async Task 指定Excelへの出力が完了すると出力モデルが開いた入力は閉じられます()
    {
        var 開いた入力 = Arrangeひな型を選択した状態();

        await tested.DownloadAsync(session);

        開いた入力.Should().ContainSingle().Which.CanRead.Should().BeFalse();
    }

    /// <summary>ひな型の読み取りが失敗しても、開いた入力を閉じることを確認します。</summary>
    [Fact]
    public async Task 読み取りが失敗したひな型でも出力モデルが開いた入力は閉じられます()
    {
        var (開く, 開いた入力) = Arrange読み取りに失敗する入力();
        tested.SelectTemplate(開く);

        _ = await Record.ExceptionAsync(() => tested.DownloadAsync(session));

        var 入力 = 開いた入力.Should().ContainSingle().Which;
        入力.Failed.Should().BeTrue();
        入力.CanRead.Should().BeFalse();
    }

    /// <summary>出力を受け取る処理が完了するまで読める状態を保ち、完了後は出力ストリームを閉じることを確認します。</summary>
    [Fact]
    public async Task 出力先が読み終えるまで出力は読み取ることができ読み終えると閉じられます()
    {
        var (tested, 渡された出力, 受け取り完了) = ArrangeFor出力先が読み終えるまで出力は読み取ることができ読み終えると閉じられます();
        var 操作 = tested.DownloadAsync(session);
        var cancellationToken = CancellationToken;

        try
        {
            var 先に完了した処理 = await Task.WhenAny(渡された出力.Task, 操作).WaitAsync(cancellationToken);
            先に完了した処理.Should().BeSameAs(渡された出力.Task);
            操作.IsCompleted.Should().BeFalse();

            var stream = await 渡された出力.Task;
            using var 内容 = new MemoryStream();
            await stream.CopyToAsync(内容, cancellationToken);
            内容.Length.Should().BeGreaterThan(0);
        }
        finally
        {
            受け取り完了.TrySetResult();
            await 操作.WaitAsync(cancellationToken);
        }

        (await 渡された出力.Task).CanRead.Should().BeFalse();
    }

    /// <summary>標準ひな型から出力を受け取った後、読み出し終了をテストから通知できるモデルを用意します。</summary>
    /// <returns>出力モデル、出力ストリームの到着通知、受け取り処理を完了させる通知。</returns>
    static (ExcelExportViewModel Tested, TaskCompletionSource<Stream> Received, TaskCompletionSource Completed)
        ArrangeFor出力先が読み終えるまで出力は読み取ることができ読み終えると閉じられます()
    {
        var (開く, _) = Arrange標準Excel();
        var 渡された出力 = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
        var 受け取り完了 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tested = new ExcelExportViewModel(() => Task.FromResult(開く()), (_, stream) =>
        {
            渡された出力.SetResult(stream);
            return 受け取り完了.Task;
        });
        return (tested, 渡された出力, 受け取り完了);
    }

    /// <summary>受け取り処理の失敗後にもモデルが所有していた出力を閉じることを確認します。</summary>
    [Fact]
    public async Task 出力先の受け取りが失敗した場合も出力ストリームを閉じます()
    {
        var (tested, 受け取った出力) = ArrangeFor出力先の受け取りが失敗した場合も出力ストリームを閉じます();

        _ = await Record.ExceptionAsync(() => tested.DownloadAsync(session));

        受け取った出力.Should().ContainSingle().Which.CanRead.Should().BeFalse();
    }

    /// <summary>受け取ったストリームを記録し、失敗を返す出力先を持つモデルを用意します。</summary>
    /// <returns>出力モデルと、出力先が受け取ったストリームの一覧。</returns>
    static (ExcelExportViewModel Tested, List<Stream> Received) ArrangeFor出力先の受け取りが失敗した場合も出力ストリームを閉じます()
    {
        var (開く, _) = Arrange標準Excel();
        List<Stream> 受け取った出力 = [];
        return (new ExcelExportViewModel(() => Task.FromResult(開く()), (_, stream) =>
        {
            受け取った出力.Add(stream);
            return Task.FromException(new IOException());
        }), 受け取った出力);
    }

    /// <summary>受け手が所有しない出力を読み取り、ファイル名と読み取った内容を記録します。</summary>
    /// <param name="fileName">出力するファイル名。</param>
    /// <param name="stream">モデルが所有する出力ストリーム。受け手は破棄しません。</param>
    /// <returns>出力の読み取りが完了したことを示すタスク。</returns>
    async Task SaveAsync(string fileName, Stream stream)
    {
        出力開始要求.Add(fileName);
        using var 内容 = new MemoryStream();
        await stream.CopyToAsync(内容, TestContext.Current.CancellationToken);
        出力要求.Add((fileName, 内容.ToArray()));
    }

    /// <summary>終了日時欄を省いたひな型の入力をモデルで指定します。</summary>
    /// <param name="forwardOnly">位置の移動を許さないストリームにするかどうか。</param>
    /// <returns>出力時に開いた入力を記録する一覧。</returns>
    List<Stream> Arrangeひな型を選択した状態(bool forwardOnly = false)
    {
        var (開く, 開いた入力) = Arrange指定Excel(forwardOnly);
        tested.SelectTemplate(開く);
        return 開いた入力;
    }

    /// <summary>終了済みと進行中の本人の記録および未使用のアーカイブ済みプロジェクトを返すセッションを用意します。</summary>
    /// <returns>本人の出力データを取得できるセッション。</returns>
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
}
