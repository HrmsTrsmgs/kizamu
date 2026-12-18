using Kizamu.Frontend.Blazor.Client.DataExchange;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

/// <summary>
/// 製品型を参照する新しいStream契約のSkipテストをコンパイルするための仮契約です。
/// 製品APIの追加時には対応する仮契約を除去し、CreateExportの呼び出しを実際のコンストラクターへ接続します。
/// </summary>
static class ExcelStreamContract
{
    /// <summary>製品の取り込みモデルで、実行時に開く入力を選択する予定の契約です。</summary>
    /// <param name="self">製品の取り込みモデル。</param>
    /// <param name="openRead">取り込み時に開く、モデルが所有する入力ストリームを返す関数。</param>
    public static void SelectFile(this ExcelImportViewModel self, Func<Stream> openRead) =>
        throw new NotImplementedException();

    /// <summary>製品の出力モデルで、実行時に開くひな型を選択する予定の契約です。</summary>
    /// <param name="self">製品の出力モデル。</param>
    /// <param name="openRead">出力時に開く、モデルが所有するひな型ストリームを返す関数。</param>
    public static void SelectTemplate(this ExcelExportViewModel self, Func<Stream> openRead) =>
        throw new NotImplementedException();

    /// <summary>製品の出力モデルに標準ひな型取得と出力先を渡す予定の契約です。</summary>
    /// <param name="openStandardTemplate">標準ひな型を開き、モデルが所有するストリームを返す操作。</param>
    /// <param name="save">ファイル名と読み出し可能なストリームを受け取り、読み出しの完了を返す操作。</param>
    /// <returns>製品の出力モデル。</returns>
    public static ExcelExportViewModel CreateExport(Func<Task<Stream>> openStandardTemplate, Func<string, Stream, Task> save) =>
        throw new NotImplementedException();
}
