using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.DataExchange;
using Microsoft.AspNetCore.Components.Forms;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static ExcelImportTestSupport;

/// <summary>Excel取り込み方法と対象ファイルの選択、保存操作を画面を介さずに検証します。</summary>
public sealed class ExcelImportViewModelTests
{
    /// <summary>モデルが保存先へ渡した追記要求を呼び出しごとに保持します。</summary>
    readonly List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> 保存要求;

    /// <summary>各ケースで操作するExcel取り込みモデルです。</summary>
    readonly ExcelImportViewModel tested;

    /// <summary>追記要求を観測できる保存先と、初期状態の取り込みモデルを用意します。</summary>
    public ExcelImportViewModelTests()
    {
        var (gateway, requests) = Arrange追記要求の受け取り();
        保存要求 = requests;
        tested = new(gateway);
    }

    /// <summary>モデルで取り込みを始めるときの初期選択を確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 1] 取り込み方法の選択状態をモデルに実装するときに解除します。")]
    public void 取り込みを始めると再構築が選ばれています()
    {
        tested.Method.Should().Be(ExcelImportMethod.Rebuild);
    }

    /// <summary>取り込み方法を追記へ変更できることを確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 2] 取り込み方法の選択操作をモデルに実装するときに解除します。")]
    public void 追記を選ぶと選択中の取り込み方法が追記になります()
    {
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.Method.Should().Be(ExcelImportMethod.Append);
    }

    /// <summary>追記から再構築に変更できることを確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 3] 追記から再構築への選択変更をモデルに実装するときに解除します。")]
    public void 追記を選んでから再構築を選ぶと選択中の取り込み方法が再構築になります()
    {
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.SelectMethod(ExcelImportMethod.Rebuild);

        tested.Method.Should().Be(ExcelImportMethod.Rebuild);
    }

    /// <summary>再構築を含む初期状態でも、ファイルがなければ取り込みを開始できないことを確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 4] 初期状態の取り込み可否をモデルに実装するときに解除します。")]
    public void ファイルが選ばれていない初期状態で取り込みはできません()
    {
        tested.CanImport.Should().BeFalse();
    }

    /// <summary>追記を選択していても、ファイルがなければ取り込みを開始できないことを確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 5] 未選択ファイルでの追記の実行可否をモデルに実装するときに解除します。")]
    public void 追記を選んでもファイルが選ばれていないと取り込みはできません()
    {
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.CanImport.Should().BeFalse();
    }

    /// <summary>追記の選択後にファイルを選ぶと取り込める状態になることを確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 6] ファイル選択による追記の実行可否の更新をモデルに実装するときに解除します。")]
    public void 追記を選んでからExcelファイルを選ぶと取り込みができます()
    {
        var ファイル = Arrange取り込み用Excel();

        tested.SelectMethod(ExcelImportMethod.Append);
        tested.SelectFile(ファイル);

        tested.CanImport.Should().BeTrue();
    }

    /// <summary>ファイル選択後に追記を選ぶ場合も取り込める状態になることを確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 7] 取り込み方法変更による追記の実行可否の更新をモデルに実装するときに解除します。")]
    public void Excelファイルを選んでから追記を選ぶと取り込みができます()
    {
        var ファイル = Arrange取り込み用Excel();

        tested.SelectFile(ファイル);
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.CanImport.Should().BeTrue();
    }

    /// <summary>選んだExcelの全データを、所属関係も保った一つの追記要求として保存先に渡すことを確認します。</summary>
    [Fact(Skip = "[Excel取り込みモデル 8] Excelからの追記操作をモデルに実装するときに解除します。")]
    public async Task Excelを追記で取り込むと保存先に全プロジェクトと所属記録を一括で渡します()
    {
        ArrangeExcelの追記を選択した状態();

        await tested.ImportAsync();

        var (プロジェクト一覧, 作業記録一覧) = 保存要求.Should().ContainSingle().Which;
        プロジェクト一覧.Select(it => (it.Name, it.IsArchived)).Should().BeEquivalentTo(
            new[] { ("資料作成", false), ("調査", false) });
        var 資料作成 = プロジェクト一覧.Single(it => it.Name == "資料作成");

        作業記録一覧.Should().HaveCount(2);
        var 完了した記録 = 作業記録一覧.Should().ContainSingle(
            it => it.StartedAt == new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9))).Which;
        完了した記録.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
        完了した記録.Project.Should().BeSameAs(資料作成);

        var 進行中の記録 = 作業記録一覧.Should().ContainSingle(
            it => it.StartedAt == new DateTimeOffset(2026, 11, 30, 13, 0, 0, TimeSpan.FromHours(9))).Which;
        進行中の記録.EndedAt.Should().BeNull();
        進行中の記録.Project.Should().BeNull();
    }

    /// <summary>取り込みモデルに記入例のExcelを選択し、取り込み方法を追記にします。</summary>
    void ArrangeExcelの追記を選択した状態()
    {
        tested.SelectFile(Arrange取り込み用Excel());
        tested.SelectMethod(ExcelImportMethod.Append);
    }

    /// <summary>記入例のExcelをブラウザーで選択したファイルとして用意します。</summary>
    /// <returns>読み出し時に記入例の実データを返すブラウザーファイル。</returns>
    static IBrowserFile Arrange取り込み用Excel()
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "KizamuDataSample.xlsx"));
        var file = new Mock<IBrowserFile>();
        file.SetupGet(it => it.Size).Returns(bytes.LongLength);
        file.Setup(it => it.OpenReadStream(It.Is<long>(size => size >= bytes.LongLength), It.IsAny<CancellationToken>())).Returns(() => new MemoryStream(bytes));
        return file.Object;
    }
}
