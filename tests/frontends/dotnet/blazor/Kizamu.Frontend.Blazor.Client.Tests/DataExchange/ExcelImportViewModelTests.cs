using AwesomeAssertions;
using Kizamu.Frontend.Blazor.Client.DataExchange;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static ExcelImportTestSupport;

/// <summary>Excel取り込み方法の選択と初期状態の取り込み可否を検証します。</summary>
public sealed class ExcelImportViewModelTests
{
    /// <summary>各ケースで操作するExcel取り込みモデルです。</summary>
    readonly ExcelImportViewModel tested;

    /// <summary>保存先と初期状態の取り込みモデルを用意します。</summary>
    public ExcelImportViewModelTests()
    {
        var (gateway, _) = Arrange追記要求の受け取り();
        tested = new(gateway);
    }

    /// <summary>モデルで取り込みを始めるときの初期選択を確認します。</summary>
    [Fact]
    public void 取り込みを始めると再構築が選ばれています()
    {
        tested.Method.Should().Be(ExcelImportMethod.Rebuild);
    }

    /// <summary>取り込み方法を追記へ変更できることを確認します。</summary>
    [Fact]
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
    [Fact]
    public void ファイルが選ばれていない初期状態で取り込みはできません()
    {
        tested.CanImport.Should().BeFalse();
    }

    /// <summary>追記を選択していても、ファイルがなければ取り込みを開始できないことを確認します。</summary>
    [Fact]
    public void 追記を選んでもファイルが選ばれていないと取り込みはできません()
    {
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.CanImport.Should().BeFalse();
    }
}
