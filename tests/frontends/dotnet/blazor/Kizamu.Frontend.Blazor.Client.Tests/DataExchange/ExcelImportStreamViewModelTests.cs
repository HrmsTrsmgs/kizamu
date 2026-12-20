using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.DataExchange;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static ExcelImportTestSupport;
using static ExcelStreamTestSupport;

/// <summary>選んだExcelの入力を実行時に開く取り込みモデルの契約を検証します。</summary>
public sealed class ExcelImportStreamViewModelTests
{
    /// <summary>モデルが保存先へ渡した要求を呼び出しごとに保持します。</summary>
    readonly List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> 保存要求;

    /// <summary>各ケースで操作する取り込みモデルです。</summary>
    readonly ExcelImportViewModel tested;

    /// <summary>追記を観測できる保存先と初期状態の取り込みモデルを準備します。</summary>
    public ExcelImportStreamViewModelTests()
    {
        var (gateway, requests) = Arrange追記要求の受け取り();
        保存要求 = requests;
        tested = new(gateway);
    }

    /// <summary>追記選択後にExcelの入力を指定すると取り込めるようになることを確認します。</summary>
    [Fact]
    public void 追記を選んでからExcelの入力を指定すると取り込みができます()
    {
        var (開く, _) = Arrange取り込み用Excel();

        tested.SelectMethod(ExcelImportMethod.Append);
        tested.SelectFile(開く);

        tested.CanImport.Should().BeTrue();
    }

    /// <summary>Excelの入力指定後に追記を選んでも取り込めることを確認します。</summary>
    [Fact]
    public void Excelの入力を指定してから追記を選ぶと取り込みができます()
    {
        var (開く, _) = Arrange取り込み用Excel();

        tested.SelectFile(開く);
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.CanImport.Should().BeTrue();
    }

    /// <summary>入力を開いて追記操作を実行するとExcelの全データと所属を一つの要求に渡すことを確認します。</summary>
    [Fact]
    public async Task Excelの入力を追記で取り込むと保存先に全プロジェクトと所属記録を一括で渡します()
    {
        ArrangeExcelの追記();

        await tested.ImportAsync();

        var (プロジェクト一覧, 作業記録一覧) = 保存要求.Single();
        プロジェクト一覧.Select(it => (it.Name, it.IsArchived)).Should().BeEquivalentTo(
            new[] { ("資料作成", false), ("調査", false) });
        var 資料作成 = プロジェクト一覧.Single(it => it.Name == "資料作成");

        作業記録一覧.Should().HaveCount(2);
        var 完了した記録 = 作業記録一覧.Single(
            it => it.StartedAt == new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
        完了した記録.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
        完了した記録.Project.Should().BeSameAs(資料作成);

        var 進行中の記録 = 作業記録一覧.Single(
            it => it.StartedAt == new DateTimeOffset(2026, 11, 30, 13, 0, 0, TimeSpan.FromHours(9)));
        進行中の記録.EndedAt.Should().BeNull();
        進行中の記録.Project.Should().BeNull();
    }

    /// <summary>プロジェクト表のないExcelの所属なし記録を追記要求に渡すことを確認します。</summary>
    [Fact]
    public async Task プロジェクト表のないExcelを追記すると所属なしの記録を保存先に渡します()
    {
        var 内容 = ArrangeForプロジェクト表のないExcelを追記すると所属なしの記録を保存先に渡します();
        tested.SelectFile(() => new MemoryStream(内容));
        tested.SelectMethod(ExcelImportMethod.Append);

        await tested.ImportAsync();

        var (プロジェクト一覧, 作業記録一覧) = 保存要求.Should().ContainSingle().Which;
        プロジェクト一覧.Should().BeEmpty();
        var 記録 = 作業記録一覧.Should().ContainSingle().Which;
        記録.StartedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
        記録.EndedAt.Should().BeNull();
        記録.Project.Should().BeNull();
    }

    /// <summary>プロジェクト表のないExcelに所属なしの記録を記入します。</summary>
    /// <returns>記入済みExcelのバイト列。</returns>
    static byte[] ArrangeForプロジェクト表のないExcelを追記すると所属なしの記録を保存先に渡します()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "CustomTimeRecordTemplateWithoutProjects.xlsx");
        using var ブック = Kizamu.DataExchange.Templates.Spreadsheets.KizamuDataBook.Open(path, allowMissingTargets: true);
        ブック.Replace(new() { TimeRecords = [new() { StartedAt = new(2026, 11, 30, 9, 15, 20) }] });
        return Excelのバイト列を作る(ブック);
    }

    /// <summary>同じ日時と所属のExcel明細2行を、別の作業記録として追記要求に渡すことを確認します。</summary>
    [Fact]
    public async Task 同じ日時と所属のExcel明細2行を追記すると別の作業記録2件を保存先に渡します()
    {
        var 内容 = ArrangeFor同じ日時と所属のExcel明細2行を追記すると別の作業記録2件を保存先に渡します();
        tested.SelectFile(() => new MemoryStream(内容));
        tested.SelectMethod(ExcelImportMethod.Append);

        await tested.ImportAsync();

        var (プロジェクト一覧, 作業記録一覧) = 保存要求.Should().ContainSingle().Which;
        var 資料作成 = プロジェクト一覧.Single(it => it.Name == "資料作成");
        作業記録一覧.Select(it => it.Id).Should().HaveCount(2).And.OnlyHaveUniqueItems();
        作業記録一覧.Should().AllSatisfy(it =>
        {
            it.StartedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
            it.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
            it.Project.Should().BeSameAs(資料作成);
        });
    }

    /// <summary>記入例に同じ完了済み明細を2行記入します。</summary>
    /// <returns>記入済みExcelのバイト列。</returns>
    static byte[] ArrangeFor同じ日時と所属のExcel明細2行を追記すると別の作業記録2件を保存先に渡します()
    {
        using var ブック = 記入例を開く();
        var データ = ブック.Read();
        var 完了済み明細 = データ.TimeRecords.First();
        データ.TimeRecords = [完了済み明細, 完了済み明細];
        ブック.Replace(データ);
        return Excelのバイト列を作る(ブック);
    }

    /// <summary>正しい明細の後に不正な明細があるExcelの追記で、保存要求を送らないことを確認します。</summary>
    [Fact]
    public async Task 不正な明細を含むExcelを追記すると保存先に要求しません()
    {
        var 内容 = ArrangeFor不正な明細を含むExcelを追記すると保存先に要求しません();
        tested.SelectFile(() => new MemoryStream(内容));
        tested.SelectMethod(ExcelImportMethod.Append);

        var 例外 = await Record.ExceptionAsync(tested.ImportAsync);
        例外?.Should().BeOfType<Marimo.SpreadsheetAsData.TableMappingException>();

        保存要求.Should().BeEmpty();
    }

    /// <summary>記入例の正しい明細の次の開始日時を不正にします。</summary>
    /// <returns>記入済みExcelのバイト列。</returns>
    static byte[] ArrangeFor不正な明細を含むExcelを追記すると保存先に要求しません()
    {
        using var ブック = 記入例を開く();
        ブック.TimeRecords.Rows.ElementAt(1)["開始日時"].Value = "不明";
        return Excelのバイト列を作る(ブック);
    }

    /// <summary>同じExcelを2回追記すると、それぞれの追記要求にファイルの10件が渡ることを確認します。</summary>
    [Fact]
    public async Task 作業記録10件の同じExcelを2回追記するとそれぞれ10件を保存先に渡します()
    {
        var 内容 = ArrangeFor作業記録10件の同じExcelを2回追記するとそれぞれ10件を保存先に渡します();
        tested.SelectFile(() => new MemoryStream(内容));
        tested.SelectMethod(ExcelImportMethod.Append);

        await tested.ImportAsync();
        保存要求.Should().ContainSingle();

        tested.SelectFile(() => new MemoryStream(内容));
        tested.SelectMethod(ExcelImportMethod.Append);
        await tested.ImportAsync();

        保存要求.Should().HaveCount(2);
        保存要求.SelectMany(it => it.Records).Select(it => it.Id).Should().HaveCount(20).And.OnlyHaveUniqueItems();
        保存要求.Should().AllSatisfy(要求 =>
        {
            var 資料作成 = 要求.Projects.Single(it => it.Name == "資料作成");
            要求.Records.Should().HaveCount(10);
            要求.Records.Should().AllSatisfy(it =>
            {
                it.StartedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
                it.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
                it.Project.Should().BeSameAs(資料作成);
            });
        });
    }

    /// <summary>同じ完了済み明細が10行入ったExcelを用意します。</summary>
    /// <returns>記入済みExcelのバイト列。</returns>
    static byte[] ArrangeFor作業記録10件の同じExcelを2回追記するとそれぞれ10件を保存先に渡します()
    {
        using var 元ブック = new ClosedXML.Excel.XLWorkbook(記入例のパス());
        元ブック.Table("TimeRecords", StringComparison.Ordinal).DataRange.LastRow().InsertRowsBelow(8);
        using var 拡張済み = new MemoryStream();
        元ブック.SaveAs(拡張済み);
        拡張済み.Position = 0;
        using var ブック = Kizamu.DataExchange.Templates.Spreadsheets.KizamuDataBook.Open(拡張済み);
        var データ = ブック.Read();
        var 完了済み明細 = データ.TimeRecords.First();
        データ.TimeRecords = [.. Enumerable.Repeat(完了済み明細, 10)];
        ブック.Replace(データ);
        return Excelのバイト列を作る(ブック);
    }

    /// <summary>再構築を選んで取り込むときに追記要求を送らないことを確認します。</summary>
    [Fact]
    public async Task 再構築を選んでExcelを取り込んでも追記要求を送りません()
    {
        var (開く, _) = Arrange取り込み用Excel();
        tested.SelectFile(開く);
        tested.SelectMethod(ExcelImportMethod.Rebuild);

        var 例外 = await Record.ExceptionAsync(tested.ImportAsync);
        if (例外 is not null)
            例外.Should().BeOfType<NotImplementedException>();

        保存要求.Should().BeEmpty();
    }

    /// <summary>入力を指定しただけでは読み取りが始まらないことを確認します。</summary>
    [Fact(Skip = "[Excel取り込みStream 4] Stream入力を実行時まで開かない契約の実装時に解除します。")]
    public void Excelの入力を指定しただけではストリームを開きません()
    {
        var (開く, 開いた入力) = Arrange取り込み用Excel();

        tested.SelectMethod(ExcelImportMethod.Append);
        tested.SelectFile(開く);

        開いた入力.Should().BeEmpty();
    }

    /// <summary>位置の移動ができないExcelの入力からも記録を取り込めることを確認します。</summary>
    [Fact(Skip = "[Excel取り込みStream 5] 位置の変更ができない入力を取り込む契約の実装時に解除します。")]
    public async Task 位置を戻せないExcelの入力も追記で取り込めます()
    {
        ArrangeExcelの追記(forwardOnly: true);

        await tested.ImportAsync();

        var (_, 作業記録一覧) = 保存要求.Single();
        作業記録一覧.Select(it => it.StartedAt).Should().BeEquivalentTo(
            [
                new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)),
                new DateTimeOffset(2026, 11, 30, 13, 0, 0, TimeSpan.FromHours(9))
            ]);
    }

    /// <summary>追記が完了したモデルが所有していた入力を破棄することを確認します。</summary>
    [Fact(Skip = "[Excel取り込みStream 6] 正常完了時の入力の破棄契約の実装時に解除します。")]
    public async Task 追記が完了すると取り込みモデルが開いた入力は閉じられます()
    {
        var 開いた入力 = ArrangeExcelの追記();

        await tested.ImportAsync();

        開いた入力.Single().CanRead.Should().BeFalse();
    }

    /// <summary>入力の読み取りが失敗しても、開いたストリームを破棄することを確認します。</summary>
    [Fact(Skip = "[Excel取り込みStream 7] 入力読み取り失敗時の取得済みストリームの破棄契約の実装時に解除します。")]
    public async Task 読み取りが失敗した入力でも取り込みモデルが開いた入力は閉じられます()
    {
        var (開く, 開いた入力) = Arrange読み取りに失敗する入力();
        tested.SelectFile(開く);
        tested.SelectMethod(ExcelImportMethod.Append);

        _ = await Record.ExceptionAsync(tested.ImportAsync);

        var 入力 = 開いた入力.Single();
        入力.Failed.Should().BeTrue();
        入力.CanRead.Should().BeFalse();
    }

    /// <summary>記入例のExcelを開きます。呼び出し元がブックを破棄します。</summary>
    /// <returns>記入例のブック。</returns>
    static Kizamu.DataExchange.Templates.Spreadsheets.KizamuDataBook 記入例を開く() =>
        Kizamu.DataExchange.Templates.Spreadsheets.KizamuDataBook.Open(記入例のパス());

    /// <summary>記入例のExcelのパスを取得します。</summary>
    /// <returns>テスト出力先にある記入例のパス。</returns>
    static string 記入例のパス() => Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "KizamuDataSample.xlsx");

    /// <summary>ブックをExcelのバイト列に保存します。ブックの所有権は呼び出し元に残ります。</summary>
    /// <param name="ブック">保存するブック。</param>
    /// <returns>保存したExcelのバイト列。</returns>
    static byte[] Excelのバイト列を作る(Kizamu.DataExchange.Templates.Spreadsheets.KizamuDataBook ブック)
    {
        using var stream = new MemoryStream();
        ブック.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>記入例のExcelの入力を指定し、追記を選択します。</summary>
    /// <param name="forwardOnly">位置の移動ができない入力を指定するかどうか。</param>
    /// <returns>実行中に開いた入力を記録する一覧。</returns>
    List<Stream> ArrangeExcelの追記(bool forwardOnly = false)
    {
        var (開く, 開いた入力) = Arrange取り込み用Excel(forwardOnly);
        tested.SelectFile(開く);
        tested.SelectMethod(ExcelImportMethod.Append);
        return 開いた入力;
    }
}
