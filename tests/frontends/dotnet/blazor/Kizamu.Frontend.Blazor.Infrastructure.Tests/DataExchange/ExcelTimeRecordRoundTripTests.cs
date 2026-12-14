using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using static Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange.ExcelTestArrangements;

namespace Kizamu.Frontend.Blazor.Infrastructure.Tests.DataExchange;

/// <summary>
/// 標準 Excel ひな型に出力した作業記録とプロジェクトを、取り込んで復元できることを検証します。
/// </summary>
public sealed class ExcelTimeRecordRoundTripTests : IDisposable
{
    /// <summary>出力する作業記録の既定の開始日時です。</summary>
    readonly DateTimeOffset 開始日時 = new(2026, 11, 30, 12, 0, 0, TimeSpan.FromHours(9));

    /// <summary>出力する終了済みの作業記録の既定の終了日時です。</summary>
    readonly DateTimeOffset 終了日時;

    /// <summary>出力した Excel ブックを取り込むためのストリームです。</summary>
    readonly MemoryStream 出力;

    /// <summary>
    /// 各テストに既定の終了日時と出力先を用意します。
    /// </summary>
    public ExcelTimeRecordRoundTripTests()
    {
        終了日時 = 開始日時.AddHours(1);
        出力 = new();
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
        var 取り込んだ記録 = ImportExported().TimeRecords.Single();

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
            [TimeRecord.Start(開始日時).End(終了日時), TimeRecord.Start(記録中の開始日時)],
            registeredProjects: [],
            template: 標準ひな型,
            destination: 出力);
        var 取り込んだ記録 = ImportExported().TimeRecords;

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
            [ArrangeProjectRecord(最初のプロジェクト, 開始日時), ArrangeProjectRecord(次のプロジェクト, 次の開始日時)],
            registeredProjects: [最初のプロジェクト, 次のプロジェクト],
            template: 標準ひな型,
            destination: 出力);
        var 取り込んだ記録とプロジェクト名 =
            from 記録 in ImportExported().TimeRecords
            select (記録.StartedAt, 記録.Project?.Name);

        取り込んだ記録とプロジェクト名.Should().BeEquivalentTo(
            [(開始日時, 最初のプロジェクト.Name), (次の開始日時, 次のプロジェクト.Name)]);
    }

    /// <summary>
    /// 標準ひな型への出力と取り込みを経ても、作業記録のないプロジェクトが登録一覧に残ることを確認します。
    /// </summary>
    [Fact]
    public void 標準Excelで往復すると作業記録が属していない登録プロジェクトも復元されます()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 記録のあるプロジェクト = new Project("調査", "research");
        var 記録のないプロジェクト = new Project("資料作成", "document-preparation");

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(記録のあるプロジェクト, 開始日時)],
            registeredProjects: [記録のあるプロジェクト, 記録のないプロジェクト],
            template: 標準ひな型,
            destination: 出力);
        var 登録プロジェクト = ImportExported().Projects;

        登録プロジェクト.Should().Contain(it => it.Name == 記録のないプロジェクト.Name);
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
            [ArrangeProjectRecord(登録プロジェクト, 開始日時), TimeRecord.Start(未指定の記録の開始日時)],
            registeredProjects: [登録プロジェクト],
            template: 標準ひな型,
            destination: 出力);
        var 未指定の記録 = ImportExported().TimeRecords.Single(it => it.StartedAt == 未指定の記録の開始日時);

        未指定の記録.Project.Should().BeNull();
    }

    /// <summary>
    /// 同じプロジェクト番号から復元した作業記録の所属先と登録一覧の項目が同じインスタンスであることを確認します。
    /// </summary>
    [Fact]
    public void 標準Excelで往復すると作業記録の所属先と登録一覧のプロジェクトは同じインスタンスです()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var 登録プロジェクト = new Project("調査", "research");

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(登録プロジェクト, 開始日時)],
            registeredProjects: [登録プロジェクト],
            template: 標準ひな型,
            destination: 出力);
        var 取り込み結果 = ImportExported();

        取り込み結果.TimeRecords.Single().Project.Should().NotBeNull().And.BeSameAs(取り込み結果.Projects.Single());
    }

    /// <summary>
    /// アーカイブ済みと通常のプロジェクトを一緒に往復しても、各状態と過去の記録の所属が保たれることを確認します。
    /// </summary>
    [Fact]
    public void 標準Excelで往復すると各登録プロジェクトのアーカイブ状態と終了済みの作業記録の所属が保たれます()
    {
        using var 標準ひな型 = ArrangeStandardTemplate();
        var アーカイブ済み = new Project("調査", "research") { IsArchived = true };
        var 通常 = new Project("資料作成", "document-preparation");
        var 次の開始日時 = 終了日時.AddHours(1);

        ExcelTimeRecordExporter.Export(
            [ArrangeProjectRecord(アーカイブ済み, 開始日時), ArrangeProjectRecord(通常, 次の開始日時)],
            registeredProjects: [アーカイブ済み, 通常],
            template: 標準ひな型,
            destination: 出力);
        var (作業記録, 登録プロジェクト) = ImportExported();
        var 取り込んだ調査 = 登録プロジェクト.Single(it => it.Name == アーカイブ済み.Name);
        var 取り込んだ資料作成 = 登録プロジェクト.Single(it => it.Name == 通常.Name);

        取り込んだ調査.IsArchived.Should().BeTrue();
        取り込んだ資料作成.IsArchived.Should().BeFalse();
        作業記録.Single(it => it.StartedAt == 開始日時).Project.Should().BeSameAs(取り込んだ調査);
        作業記録.Single(it => it.StartedAt == 次の開始日時).Project.Should().BeSameAs(取り込んだ資料作成);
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
            [ArrangeProjectRecord(登録プロジェクト, 開始日時), ArrangeProjectRecord(登録プロジェクト, 終了日時.AddHours(1))],
            registeredProjects: [登録プロジェクト],
            template: 標準ひな型,
            destination: 出力);
        var 取り込んだ記録 = ImportExported().TimeRecords;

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
            [ArrangeProjectRecord(最初のプロジェクト, 開始日時), ArrangeProjectRecord(次のプロジェクト, 終了日時.AddHours(1))],
            registeredProjects: [最初のプロジェクト, 次のプロジェクト],
            template: 標準ひな型,
            destination: 出力);
        var 取り込んだ記録 = ImportExported().TimeRecords;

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
            [ArrangeProjectRecord(登録一覧にないプロジェクト, 開始日時)],
            registeredProjects: [],
            template: 標準ひな型,
            destination: 出力);
        var 取り込んだ記録 = ImportExported().TimeRecords.Single();

        (取り込んだ記録.Project?.Name).Should().Be(登録一覧にないプロジェクト.Name);
    }

    /// <summary>
    /// テストで使用した出力のストリームを閉じます。
    /// </summary>
    public void Dispose() => 出力.Dispose();

    /// <summary>
    /// 書き込まれた出力を先頭から取り込みます。
    /// </summary>
    /// <returns>出力から取り込んだ作業記録と登録プロジェクト。</returns>
    (IReadOnlyList<TimeRecord> TimeRecords, IReadOnlyCollection<Project> Projects) ImportExported()
    {
        出力.Position = 0;
        return ExcelTimeRecordImporter.Import(出力);
    }
}
