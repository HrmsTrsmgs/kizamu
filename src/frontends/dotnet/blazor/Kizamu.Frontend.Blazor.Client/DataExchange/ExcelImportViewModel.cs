using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Kizamu.Frontend.Blazor.Presentation.DataExchange;
using Microsoft.AspNetCore.Components.Forms;

namespace Kizamu.Frontend.Blazor.Client.DataExchange;

/// <summary>Excel取り込み方法を表します。</summary>
enum ExcelImportMethod
{
    /// <summary>既存データを選択ファイルの内容で置き換えます。</summary>
    Rebuild,
    /// <summary>選択ファイルの内容を既存データに追加します。</summary>
    Append
}

/// <summary>本人のデータをExcelから取り込む画面の状態を管理します。</summary>
/// <param name="gateway">本人のデータの取り込み先。</param>
sealed class ExcelImportViewModel(IDataImportGateway gateway)
{
    /// <summary>取り込み時に選択された入力を開く操作です。</summary>
    Func<Stream>? openRead;

    /// <summary>選択中の取り込み方法を取得します。</summary>
    public ExcelImportMethod Method { get; private set; } = ExcelImportMethod.Rebuild;

    /// <summary>選択状態で取り込みを実行できるかを取得します。</summary>
    public bool CanImport => openRead is not null;

    /// <summary>取り込むExcelファイルを選択します。</summary>
    /// <param name="file">取り込み対象のブラウザーファイル。</param>
    /// <exception cref="NotImplementedException">現段階ではこの操作は未実装です。</exception>
    public void SelectFile(IBrowserFile file) => throw new NotImplementedException();

    /// <summary>取り込み時に開くExcel入力を選択します。</summary>
    /// <param name="openRead">取り込み時に開き、モデルが所有する入力ストリームを返す操作。</param>
    public void SelectFile(Func<Stream> openRead) => this.openRead = openRead;

    /// <summary>取り込み方法を選択します。</summary>
    /// <param name="method">選択する取り込み方法。</param>
    public void SelectMethod(ExcelImportMethod method) => Method = method;

    /// <summary>選択中の方法とファイルで本人のデータを取り込みます。入力を開き、処理終了時に破棄します。</summary>
    /// <remarks>呼び出し前に入力を選択し、CanImport を確認してください。</remarks>
    /// <exception cref="NotImplementedException">再構築は未実装です。</exception>
    /// <returns>選択内容の保存操作が完了したことを示すタスク。</returns>
    public async Task ImportAsync()
    {
        if (Method != ExcelImportMethod.Append)
            throw new NotImplementedException();

        using var source = openRead!();
        using var workbook = new MemoryStream();
        await source.CopyToAsync(workbook);
        workbook.Position = 0;
        var (records, projects) = ExcelTimeRecordImporter.Import(workbook);
        await gateway.AppendAsync(projects, records);
    }
}
