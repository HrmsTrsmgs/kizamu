using Kizamu.Frontend.Blazor.Presentation.DataExchange;
using Microsoft.AspNetCore.Components.Forms;

namespace Kizamu.Frontend.Blazor.Client.DataExchange;

/// <summary>取り込み方法を表すコンパイル用プレースホルダーです。製品の契約追加時にこのファイルを除去します。</summary>
enum ExcelImportMethod
{
    /// <summary>既存データを選択ファイルの内容で置き換えます。</summary>
    Rebuild,
    /// <summary>選択ファイルの内容を既存データに追加します。</summary>
    Append
}

/// <summary>
/// 未実装の製品ViewModelを参照するSkipテストのコンパイル用プレースホルダーです。
/// 同名の製品型を追加するときにこのファイルを除去し、テストを製品型へ接続します。
/// </summary>
sealed class ExcelImportViewModel
{
    /// <summary>本人の保存先を指定して取り込みモデルを用意する契約です。</summary>
    /// <param name="gateway">本人のデータの取り込み先。</param>
    public ExcelImportViewModel(IDataImportGateway gateway) { }

    /// <summary>選択中の取り込み方法を取得します。</summary>
    public ExcelImportMethod Method => throw new NotImplementedException();

    /// <summary>選択状態で取り込みを実行できるかを取得します。</summary>
    public bool CanImport => throw new NotImplementedException();

    /// <summary>取り込むExcelファイルを選択します。</summary>
    /// <param name="file">取り込み対象のブラウザーファイル。</param>
    public void SelectFile(IBrowserFile file) => throw new NotImplementedException();

    /// <summary>取り込み方法を選択します。</summary>
    /// <param name="method">選択する取り込み方法。</param>
    public void SelectMethod(ExcelImportMethod method) => throw new NotImplementedException();

    /// <summary>選択中の方法とファイルで本人のデータを取り込みます。</summary>
    /// <returns>選択内容の保存操作が完了したことを示すタスク。</returns>
    public Task ImportAsync() => throw new NotImplementedException();
}
