using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.DataExchange;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static ExcelImportTestSupport;

/// <summary>Excel取り込み方法の選択と取り込み可否と保存要求を検証します。</summary>
public sealed class ExcelImportViewModelTests
{
    /// <summary>保存先に渡された要求を記録します。</summary>
    readonly List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> 保存要求;

    /// <summary>各ケースで操作するExcel取り込みモデルです。</summary>
    readonly ExcelImportViewModel tested;

    /// <summary>保存先と初期状態の取り込みモデルを用意します。</summary>
    public ExcelImportViewModelTests()
    {
        var (gateway, requests) = Arrange追記要求の受け取り();
        保存要求 = requests;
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
    [Fact(Skip = "再構築への選択変更をRedから確認するときに解除します。")]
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

    /// <summary>追記選択後にExcelの入力を指定すると取り込めるようになることを確認します。</summary>
    [Fact]
    public void 追記を選んでからExcelの入力を指定すると取り込みができます()
    {
        tested.SelectMethod(ExcelImportMethod.Append);
        tested.SelectFile(開かれない入力);

        tested.CanImport.Should().BeTrue();
    }

    /// <summary>Excelの入力指定後に追記を選んでも取り込めることを確認します。</summary>
    [Fact]
    public void Excelの入力を指定してから追記を選ぶと取り込みができます()
    {
        tested.SelectFile(開かれない入力);
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.CanImport.Should().BeTrue();
    }

    /// <summary>取り込み先が未登録の場合は入力と追記を選んでも取り込めないことを確認します。</summary>
    [Fact(Skip = "取り込み先が未登録の場合の取り込み可否をRedから確認するときに解除します。")]
    public void 取り込み先が未登録ならExcelの入力と追記を選んでも取り込みはできません()
    {
        // 未登録の保存先を指定するため、現行の非nullable契約を意図的に外します。
        var tested = new ExcelImportViewModel(null!);

        tested.SelectFile(開かれない入力);
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.CanImport.Should().BeFalse();
    }

    /// <summary>入力と追記を選んだ後、再構築に切り替えると取り込めないことを確認します。</summary>
    [Fact(Skip = "再構築に切り替えた場合の取り込み可否をRedから確認するときに解除します。")]
    public void Excelの入力と追記を選んでから再構築に切り替えると取り込みはできません()
    {
        tested.SelectFile(開かれない入力);
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.SelectMethod(ExcelImportMethod.Rebuild);

        tested.CanImport.Should().BeFalse();
    }

    /// <summary>ファイルと追記の選択だけでは保存要求を送らないことを確認します。</summary>
    [Fact(Skip = "選択だけでは保存要求を送らないことをRedから確認するときに解除します。")]
    public void Excelと追記を選んだだけでは保存要求を送りません()
    {
        tested.SelectFile(開かれない入力);
        tested.SelectMethod(ExcelImportMethod.Append);

        保存要求.Should().BeEmpty();
    }

    /// <summary>追記から再構築への切り替えだけでは保存要求を送らないことを確認します。</summary>
    [Fact(Skip = "再構築への切り替えだけでは保存要求を送らないことをRedから確認するときに解除します。")]
    public void 再構築に切り替えただけでは保存要求を送りません()
    {
        tested.SelectFile(開かれない入力);
        tested.SelectMethod(ExcelImportMethod.Append);

        tested.SelectMethod(ExcelImportMethod.Rebuild);

        保存要求.Should().BeEmpty();
    }

    /// <summary>選択操作で開かれた場合に失敗する入力です。</summary>
    /// <returns>選択操作では呼び出されないためストリームを返しません。</returns>
    /// <exception cref="InvalidOperationException">呼び出された場合は常に発生します。</exception>
    static Stream 開かれない入力() => throw new InvalidOperationException();
}
