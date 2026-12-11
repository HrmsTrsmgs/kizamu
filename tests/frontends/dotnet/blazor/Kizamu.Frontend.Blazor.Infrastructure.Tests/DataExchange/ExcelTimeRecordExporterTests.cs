using AwesomeAssertions;
using Kizamu.DataExchange.Templates.Spreadsheets;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Marimo.SpreadsheetAsData;
using TimeRecordRow = Kizamu.DataExchange.Templates.Spreadsheets.TimeRecords;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// 利用者が選んだ Excel ひな型への作業記録の出力と、出力した記録の取り込みを検証します。
/// </summary>
public sealed class ExcelTimeRecordExporterTests : IDisposable
{
    /// <summary>ひな型に書き込む作業記録の開始日時です。</summary>
    readonly DateTimeOffset 開始日時 = new(2026, 11, 30, 12, 0, 0, TimeSpan.FromHours(9));

    /// <summary>ひな型に書き込む作業記録の終了日時です。</summary>
    readonly DateTimeOffset 終了日時;

    /// <summary>ひな型に書き込む終了済みの作業記録です。</summary>
    readonly TimeRecord 作業記録;

    /// <summary>ひな型を使った出力を読み戻すためのストリームです。</summary>
    readonly MemoryStream 出力;

    /// <summary>
    /// 各テストに終了済みの作業記録と出力先を用意します。
    /// </summary>
    public ExcelTimeRecordExporterTests()
    {
        終了日時 = 開始日時.AddHours(1);
        作業記録 = TimeRecord.Start(開始日時).End(終了日時);
        出力 = new();
    }

    /// <summary>
    /// 標準ひな型に出力した作業記録の開始・終了日時を Excel の日時値として読み戻せることを確認します。
    /// </summary>
    [Fact]
    public void 標準Excelひな型に終了済みの作業記録を出力すると開始日時と終了日時がExcel日時として入ります()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();

        ExcelTimeRecordExporter.Export([作業記録], registeredProjects: [], template: 標準ひな型, destination: 出力);

        using var ブック = OpenExportedDataBook();
        var 作業記録行 = ブック.TimeRecords.Single();
        作業記録行.StartedAt.Should().Be(開始日時.DateTime);
        作業記録行.EndedAt.Should().Be(終了日時.DateTime);
    }

    /// <summary>
    /// 作業記録の所属先でもある登録プロジェクトの名前が、標準ひな型のプロジェクト表に一度だけ入ることを確認します。
    /// </summary>
    [Fact]
    public void 標準Excelひな型に作業記録と所属先の登録プロジェクトを出力するとプロジェクト表に所属先の名前が一度だけ入ります()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 登録プロジェクト = new Project("調査", "research");

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(登録プロジェクト)],
            registeredProjects: [登録プロジェクト],
            template: 標準ひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.Projects.Should().ContainSingle(it => it.Name == 登録プロジェクト.Name);
    }

    /// <summary>
    /// 作業記録に使われていない登録プロジェクトの名前も、標準ひな型のプロジェクト表に出力されることを確認します。
    /// </summary>
    [Fact]
    public void 標準Excelに作業記録と登録プロジェクトを出力すると作業記録のないプロジェクト名も入ります()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        const string 登録プロジェクト名 = "資料作成";

        ExcelTimeRecordExporter.Export(
            [作業記録],
            registeredProjects: [new(登録プロジェクト名, "document-preparation")],
            template: 標準ひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.Projects.Select(it => it.Name).Should().Contain(登録プロジェクト名);
    }

    /// <summary>
    /// 配布する標準ひな型に登録プロジェクトを2件出力すると、プロジェクト表に両方の名前が入ることを確認します。
    /// </summary>
    [Fact]
    public void 標準Excelひな型に登録プロジェクトを2件出力するとプロジェクト表に両方の名前が入ります()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();

        ExcelTimeRecordExporter.Export(
            [作業記録],
            registeredProjects: [new("調査", "research"), new("資料作成", "document-preparation")],
            template: 標準ひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.Projects.Select(it => it.Name).Should().BeEquivalentTo(["調査", "資料作成"]);
    }

    /// <summary>
    /// 標準ひな型に出力した記録を取り込むと、開始と終了の時点が保たれることを確認します。
    /// </summary>
    [Fact]
    public void 終了済みの作業記録を標準Excelひな型に出力して取り込むと開始と終了の時点が保たれます()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 開始時点 = new DateTimeOffset(2026, 11, 30, 16, 30, 0, TimeSpan.Zero);
        var 終了時点 = 開始時点.AddHours(1);

        ExcelTimeRecordExporter.Export(
            [TimeRecord.Start(開始時点).End(終了時点)],
            registeredProjects: [],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;
        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(出力).Single();

        取り込んだ記録.StartedAt.Should().Be(開始時点);
        取り込んだ記録.EndedAt.Should().Be(終了時点);
    }

    /// <summary>
    /// 終了済みと記録中の作業記録を往復しても、それぞれの開始・終了の時点が保たれることを確認します。
    /// </summary>
    [Fact]
    public void 複数の作業記録を標準Excelひな型に出力して取り込むと各記録の開始と終了の時点が保たれます()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 記録中の開始日時 = 終了日時.AddHours(1);

        ExcelTimeRecordExporter.Export(
            [作業記録, TimeRecord.Start(記録中の開始日時)],
            registeredProjects: [],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;
        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(出力);

        取り込んだ記録.Select(it => (it.StartedAt, it.EndedAt)).Should().BeEquivalentTo(
            [(開始日時, (DateTimeOffset?)終了日時), (記録中の開始日時, (DateTimeOffset?)null)]);
    }

    /// <summary>
    /// 標準ひな型への出力と取り込みを経て、各作業記録に対応するプロジェクト名が復元されることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト付きの作業記録を標準Excelひな型に出力して取り込むと各記録と所属先の名前の対応が復元されます()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 最初のプロジェクト = new Project("調査", "research");
        var 次のプロジェクト = new Project("資料作成", "document-preparation");
        var 次の開始日時 = 終了日時.AddHours(1);

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(最初のプロジェクト), ArrangeProjectRecord(次のプロジェクト, 次の開始日時)],
            registeredProjects: [最初のプロジェクト, 次のプロジェクト],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;
        var 取り込んだ記録とプロジェクト名 =
            from 記録 in ExcelTimeRecordImporter.Import(出力)
            select (記録.StartedAt, 記録.Project?.Name);

        取り込んだ記録とプロジェクト名.Should().BeEquivalentTo(
            [(開始日時, 最初のプロジェクト.Name), (次の開始日時, 次のプロジェクト.Name)]);
    }

    /// <summary>
    /// 標準ひな型への出力と取り込みを経ても、所属を指定していない作業記録がプロジェクト未指定であることを確認します。
    /// </summary>
    [Fact]
    public void 所属がある記録とプロジェクト未指定の記録を標準Excelで往復しても未指定の記録は未指定のままです()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 登録プロジェクト = new Project("調査", "research");
        var 未指定の記録の開始日時 = 終了日時.AddHours(1);

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(登録プロジェクト), TimeRecord.Start(未指定の記録の開始日時)],
            registeredProjects: [登録プロジェクト],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;

        var 未指定の記録 = ExcelTimeRecordImporter.Import(出力).Single(it => it.StartedAt == 未指定の記録の開始日時);

        未指定の記録.Project.Should().BeNull();
    }

    /// <summary>
    /// 標準ひな型への出力と取り込みを経ても、同じプロジェクトの作業記録が同じ所属先を持つことを確認します。
    /// </summary>
    [Fact]
    public void 同じプロジェクトの作業記録2件を標準Excelで往復すると両方の記録が同じプロジェクトに属します()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 登録プロジェクト = new Project("調査", "research");

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(登録プロジェクト), ArrangeProjectRecord(登録プロジェクト, 終了日時.AddHours(1))],
            registeredProjects: [登録プロジェクト],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;
        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(出力);

        取り込んだ記録.Should().HaveCount(2);
        取り込んだ記録.First().Project.Should().NotBeNull();
        取り込んだ記録.Last().Project.Should().BeSameAs(取り込んだ記録.First().Project);
    }

    /// <summary>
    /// 標準ひな型への出力と取り込みを経ても、名前が同じ別々のプロジェクトが一つにまとまらないことを確認します。
    /// </summary>
    [Fact]
    public void 同名の別々のプロジェクトの作業記録を標準Excelで往復すると別々のプロジェクトのままです()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 最初のプロジェクト = new Project("打ち合わせ", "customer-a");
        var 次のプロジェクト = new Project("打ち合わせ", "customer-b");

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(最初のプロジェクト), ArrangeProjectRecord(次のプロジェクト, 終了日時.AddHours(1))],
            registeredProjects: [最初のプロジェクト, 次のプロジェクト],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;
        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(出力);

        取り込んだ記録.Select(it => it.Project).Should().HaveCount(2).And.NotContainNulls().And.OnlyHaveUniqueItems();
    }

    /// <summary>
    /// 登録一覧にないプロジェクトに属する作業記録も、標準ひな型への出力と取り込みを経て所属先の名前が復元されることを確認します。
    /// </summary>
    [Fact]
    public void 登録一覧にないプロジェクトの作業記録を標準Excelで往復すると所属先の名前が復元されます()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 登録一覧にないプロジェクト = new Project("調査", "research");

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(登録一覧にないプロジェクト)],
            registeredProjects: [],
            template: 標準ひな型,
            destination: 出力);
        出力.Position = 0;
        var 取り込んだ記録 = ExcelTimeRecordImporter.Import(出力).Single();

        (取り込んだ記録.Project?.Name).Should().Be(登録一覧にないプロジェクト.Name);
    }

    /// <summary>
    /// 保存先が付けたプロジェクトの識別子を、利用者向けの Excel に書き出さないことを確認します。
    /// </summary>
    [Fact(Skip = "[作業記録とプロジェクトの復元 11] Excelでプロジェクトを番号で対応づけるときに解除します。")]
    public void 識別子を持つプロジェクトを標準Excelに出力すると識別子はどの表にも入りません()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        const string 保存先の識別子 = "stored-project-id";
        var 登録プロジェクト = new Project("調査", 保存先の識別子);

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(登録プロジェクト)],
            registeredProjects: [登録プロジェクト],
            template: 標準ひな型,
            destination: 出力);

        using var ブック = OpenExportedWorkbook();
        var 表の値 =
            from 表 in ブック.Tables
            from 行 in 表.Rows
            from 列 in 表.Columns
            select 行[列.Name].Value as object;
        表の値.Should().NotContain(保存先の識別子);
    }

    /// <summary>
    /// UTC の開始日時を、日本時間に換算した Excel の日時値として読み戻せることを確認します。
    /// </summary>
    [Fact]
    public void UTCで開始した作業記録をExcelに出力すると開始日時が日本時間のExcel日時として入ります()
    {
        using var ひな型 = ArrangeTemplate();
        var UTCの開始日時 = new DateTimeOffset(2026, 11, 30, 16, 30, 0, TimeSpan.Zero);

        ExcelTimeRecordExporter.Export(
            [TimeRecord.Start(UTCの開始日時)],
            registeredProjects: [],
            template: ひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.TimeRecords.First().StartedAt.Should().Be(new DateTime(2026, 12, 1, 1, 30, 0));
    }

    /// <summary>
    /// 指定したひな型のタイトルが残り、同じブックに本人の記録が書き込まれることを確認します。
    /// </summary>
    [Fact]
    public void 利用者が指定したExcelひな型に本人の作業記録を出力すると指定した帳票タイトルと記録の開始日時が入ります()
    {
        using var 指定したひな型 = ArrangeTemplate();

        ExcelTimeRecordExporter.Export([作業記録], registeredProjects: [], template: 指定したひな型, destination: 出力);

        using var ブック = OpenExportedDataBook();
        var 作業記録シート = ブック.Sheets["作業記録"];
        (作業記録シート.Cells["B2"].Value as object).Should().Be("開発チームの作業日報");
        ブック.TimeRecords.First().StartedAt.Should().Be(開始日時.DateTime);
    }

    /// <summary>
    /// 終了済みの作業記録の終了日時が Excel の日時値として読み戻せることを確認します。
    /// </summary>
    [Fact]
    public void 指定したExcelひな型に終了済みの作業記録を出力すると終了日時がExcel日時として入ります()
    {
        using var 指定したひな型 = ArrangeTemplate();

        ExcelTimeRecordExporter.Export([作業記録], registeredProjects: [], template: 指定したひな型, destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.TimeRecords.First().EndedAt.Should().Be(終了日時.DateTime);
    }

    /// <summary>
    /// 記録中の作業記録を出力した明細で、開始日時列に日時が入り、終了日時列の値が空欄になることを確認します。
    /// </summary>
    [Fact]
    public void 指定したExcelひな型に記録中の作業記録を出力すると開始日時が入り終了日時は空欄です()
    {
        using var 指定したひな型 = ArrangeTemplate();

        ExcelTimeRecordExporter.Export(
            [TimeRecord.Start(開始日時)],
            registeredProjects: [],
            template: 指定したひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        var 作業記録行 = ブック.TimeRecords.First();
        作業記録行.StartedAt.Should().Be(開始日時.DateTime);
        作業記録行.EndedAt.Should().BeNull();
    }

    /// <summary>
    /// 終了日時列を削除したひな型では、開始日時だけが Excel の日時値として出力されることを確認します。
    /// </summary>
    [Fact]
    public void 終了日時列を削除したExcelひな型に終了済みの記録を出力すると開始日時列だけにExcel日時が入ります()
    {
        using var 終了日時列を削除したひな型 = ArrangeTemplate("CustomTimeRecordTemplateWithoutEndedAt.xlsx");

        ExcelTimeRecordExporter.Export(
            [作業記録],
            registeredProjects: [],
            template: 終了日時列を削除したひな型,
            destination: 出力);

        using var ブック = OpenExportedWorkbook();
        var 作業記録テーブル = ブック.Tables["TimeRecords"];
        作業記録テーブル.Columns.Select(it => it.Name).Should().Equal("開始日時");
        (作業記録テーブル.Rows.First()["開始日時"].Value as object).Should().Be(開始日時.DateTime);
    }

    /// <summary>
    /// ひな型の明細行数を超える作業記録も、各記録の開始日時と終了日時が別々の明細に入ることを確認します。
    /// </summary>
    [Fact]
    public void 明細行が1行のExcelひな型に終了済みの記録を2件出力すると各記録の開始日時と終了日時が別々の明細にExcel日時として入ります()
    {
        using var 指定したひな型 = ArrangeTemplate();
        var 二件目の開始日時 = 終了日時.AddHours(1);
        var 二件目の終了日時 = 二件目の開始日時.AddHours(2);

        ExcelTimeRecordExporter.Export(
            [作業記録, TimeRecord.Start(二件目の開始日時).End(二件目の終了日時)],
            registeredProjects: [],
            template: 指定したひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.TimeRecords.Select(it => (it.StartedAt, it.EndedAt)).Should().BeEquivalentTo<(DateTime?, DateTime?)>(
            [(開始日時.DateTime, 終了日時.DateTime), (二件目の開始日時.DateTime, 二件目の終了日時.DateTime)]);
    }

    /// <summary>
    /// 記録より多い明細があるひな型では、先頭の明細に記録が入り、残りの明細は空欄のまま残ることを確認します。
    /// </summary>
    [Fact]
    public void 空の明細が3行あるExcelひな型に終了済みの記録を1件出力すると先頭に記録が入り残り2行は空欄で残ります()
    {
        using var 空の明細が3行あるひな型 = ArrangeTemplate("CustomTimeRecordTemplateWithThreeBlankRows.xlsx");

        ExcelTimeRecordExporter.Export(
            [作業記録],
            registeredProjects: [],
            template: 空の明細が3行あるひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        TimeRecordRow[] 明細 = [.. ブック.TimeRecords];
        明細.Should().HaveCount(3);
        明細.First().StartedAt.Should().Be(開始日時.DateTime);
        明細.First().EndedAt.Should().Be(終了日時.DateTime);
        明細.Skip(1).Should().AllSatisfy(it =>
        {
            it.StartedAt.Should().BeNull();
            it.EndedAt.Should().BeNull();
        });
    }

    /// <summary>
    /// 登録プロジェクトがない状態で作業記録を出力すると、ひな型に入っていたプロジェクト名が残ることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト名が入ったExcelひな型に作業記録を出力してもプロジェクト名は変わりません()
    {
        using var ひな型 = ArrangeForプロジェクト名が入ったExcelひな型に作業記録を出力してもプロジェクト名は変わりません();

        ExcelTimeRecordExporter.Export([作業記録], registeredProjects: [], template: ひな型, destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.Projects.Single().Name.Should().Be("既存プロジェクト");
    }

    /// <summary>
    /// 標準ひな型のプロジェクト表に既存の名前を入れます。
    /// </summary>
    /// <returns>名前を入れたひな型を先頭から読めるストリーム。</returns>
    static MemoryStream ArrangeForプロジェクト名が入ったExcelひな型に作業記録を出力してもプロジェクト名は変わりません()
    {
        using var 元ひな型 = ArrangeTemplate();
        using var ブック = Workbook.Open(元ひな型);
        ブック.Tables["Projects"].Rows.Single()["プロジェクト名"].Value = "既存プロジェクト";
        var ひな型 = new MemoryStream();
        ブック.SaveAs(ひな型);
        ひな型.Position = 0;
        return ひな型;
    }

    /// <summary>
    /// 登録プロジェクトがあっても、プロジェクト表を省いたひな型に作業記録が出力され、プロジェクト表は追加されないことを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト表がないExcelひな型に登録プロジェクトと作業記録を出力すると作業記録が入りプロジェクト表は追加されません()
    {
        using var ひな型 = ArrangeTemplate("CustomTimeRecordTemplateWithoutProjects.xlsx");

        ExcelTimeRecordExporter.Export(
            [作業記録],
            registeredProjects: [new("調査", "research")],
            template: ひな型,
            destination: 出力);

        using var ブック = OpenExportedWorkbook();
        ブック.Tables.Select(it => it.Name).Should().NotContain("Projects");
        (ブック.Tables["TimeRecords"].Rows.Single()["開始日時"].Value as object).Should().Be(開始日時.DateTime);
    }

    /// <summary>
    /// 作業記録表とプロジェクト表の両方で明細が不足する場合に、各作業記録の開始日時と登録プロジェクトの名前が出力されることを確認します。
    /// </summary>
    [Fact]
    public void 明細行が1行ずつのExcelひな型に作業記録と登録プロジェクトを2件ずつ出力すると各記録の開始日時とプロジェクト名が入ります()
    {
        using var ひな型 = ArrangeTemplate();
        var 次の開始日時 = 終了日時.AddHours(1);

        ExcelTimeRecordExporter.Export(
            [作業記録, TimeRecord.Start(次の開始日時)],
            registeredProjects: [new("調査", "research"), new("資料作成", "document-preparation")],
            template: ひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.TimeRecords.Select(it => it.StartedAt)
            .Should().BeEquivalentTo([開始日時.DateTime, 次の開始日時.DateTime]);
        ブック.Projects.Select(it => it.Name).Should().BeEquivalentTo(["調査", "資料作成"]);
    }

    /// <summary>
    /// 読み込み位置が先頭でないひな型を指定すると、ひな型の引数が不正である例外になることを確認します。
    /// </summary>
    [Fact]
    public void 読み込み位置が先頭でないExcelひな型を指定して出力すると引数の例外になります()
    {
        using var ひな型 = ArrangeTemplate();
        ひな型.Position = 1;

        var 出力操作 = () => ExcelTimeRecordExporter.Export(
            [作業記録],
            registeredProjects: [],
            template: ひな型,
            destination: 出力);

        出力操作.Should().Throw<ArgumentException>().WithParameterName("template");
    }

    /// <summary>
    /// 位置を戻せないストリームのひな型でも、不足する明細行を追加して各作業記録が出力されることを確認します。
    /// </summary>
    [Fact]
    public void 明細行が1行の位置を戻せないExcelひな型に作業記録を2件出力すると各記録の開始日時が入ります()
    {
        using var ひな型 = ArrangeFor明細行が1行の位置を戻せないExcelひな型に作業記録を2件出力すると各記録の開始日時が入ります();
        var 次の開始日時 = 終了日時.AddHours(1);

        ExcelTimeRecordExporter.Export(
            [作業記録, TimeRecord.Start(次の開始日時)],
            registeredProjects: [],
            template: ひな型,
            destination: 出力);

        using var ブック = OpenExportedDataBook();
        ブック.TimeRecords.Select(it => it.StartedAt)
            .Should().BeEquivalentTo([開始日時.DateTime, 次の開始日時.DateTime]);
    }

    /// <summary>
    /// 明細行が1行のひな型の内容を、位置を戻せないストリームとして用意します。
    /// </summary>
    /// <returns>ひな型の内容を先頭から順に読むストリーム。</returns>
    static ForwardOnlyStream ArrangeFor明細行が1行の位置を戻せないExcelひな型に作業記録を2件出力すると各記録の開始日時が入ります()
    {
        using var ひな型 = ArrangeTemplate();
        var 内容 = new byte[ひな型.Length];
        ひな型.ReadExactly(内容);
        return new(内容);
    }

    /// <summary>
    /// テストで使用した出力のストリームを閉じます。
    /// </summary>
    public void Dispose() => 出力.Dispose();

    /// <summary>
    /// 書き込まれた出力を先頭から Excel ブックとして開きます。
    /// </summary>
    /// <returns>出力を読み込んだ Excel ブック。</returns>
    Workbook OpenExportedWorkbook()
    {
        出力.Position = 0;
        return Workbook.Open(出力);
    }

    /// <summary>
    /// 書き込まれた出力を先頭から型付きの Excel ブックとして開きます。
    /// </summary>
    /// <returns>出力を読み込んだ型付きの Excel ブック。</returns>
    KizamuDataBook OpenExportedDataBook()
    {
        出力.Position = 0;
        return KizamuDataBook.Open(出力);
    }

    /// <summary>
    /// 既定と同じ長さで、指定したプロジェクトに属する終了済みの作業記録を用意します。
    /// </summary>
    /// <param name="project">作業記録の所属先。</param>
    /// <param name="startedAt">開始日時。省略すると既定の開始日時にします。</param>
    /// <returns>用意した作業記録。</returns>
    TimeRecord ArrangeProjectRecord(Project project, DateTimeOffset? startedAt = null)
    {
        var 記録の開始日時 = startedAt ?? 開始日時;
        return new(Guid.NewGuid(), 記録の開始日時, 記録の開始日時 + (終了日時 - 開始日時), project);
    }

    /// <summary>
    /// 製品が配布する標準 Excel ひな型を読み取り用に開きます。
    /// </summary>
    /// <returns>標準ひな型を読み取るストリーム。</returns>
    static FileStream ArrangeStandardTemplate()
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx"));

    /// <summary>
    /// テスト用ひな型を開きます。指定がなければ開始日時列と終了日時列を持つひな型を使用します。
    /// </summary>
    /// <param name="fileName">開くテスト用ひな型のファイル名。</param>
    /// <returns>テスト用ひな型を読み取るストリーム。</returns>
    static FileStream ArrangeTemplate(string fileName = "CustomTimeRecordTemplate.xlsx")
        => File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", fileName));

    /// <summary>
    /// 先頭から順に読むことだけができ、位置の取得と変更はできないストリームです。
    /// </summary>
    /// <param name="content">読み取らせるひな型の内容。</param>
    sealed class ForwardOnlyStream(byte[] content) : MemoryStream(content, writable: false)
    {
        /// <summary>
        /// 位置を移動できないストリームであることを示します。
        /// </summary>
        public override bool CanSeek => false;

        /// <summary>
        /// 位置の取得も変更も <see cref="NotSupportedException"/> にします。
        /// </summary>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>
        /// 位置の移動を <see cref="NotSupportedException"/> にします。
        /// </summary>
        public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();
    }
}
