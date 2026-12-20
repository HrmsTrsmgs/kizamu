using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Kizamu.Frontend.Blazor.Presentation;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Kizamu.Frontend.Blazor.Client.DataExchange;

/// <summary>選択したExcelひな型を保持し、本人データのファイル出力を管理します。</summary>
/// <param name="http">標準ひな型の取得に使うクライアント。</param>
/// <param name="js">出力したExcelをブラウザーに渡すJavaScriptの呼び出し先。</param>
sealed class ExcelExportViewModel(HttpClient http, IJSRuntime js)
{
    /// <summary>画面のリンクと本人データのExcel出力が共用する標準ひな型の配信先です。</summary>
    public const string StandardExcelTemplatePath = "/templates/KizamuData.xlsx";

    /// <summary>本人データの出力に使う選択済みのExcelひな型です。</summary>
    IBrowserFile? selectedTemplate;

    /// <summary>次のExcel出力で使うひな型を選択します。</summary>
    public void SelectTemplate(IBrowserFile file) => selectedTemplate = file;

    /// <summary>本人の記録とプロジェクトを選択されたひな型または標準Excelに出力してブラウザーへ渡します。</summary>
    public async Task DownloadAsync(RecordingViewSession session)
    {
        var (records, projects) = await session.GetExportDataAsync();
        using var template = await GetTemplateAsync();
        using var output = new MemoryStream();
        ExcelTimeRecordExporter.Export(records, projects, template, output);
        await SaveAsync(output);
    }

    /// <summary>選択されたひな型があれば使い、なければ標準ひな型を取得します。</summary>
    async Task<Stream> GetTemplateAsync() =>
        selectedTemplate is { } file
            ? await ReadTemplateAsync(file)
            : await http.GetStreamAsync(StandardExcelTemplatePath);

    /// <summary>ブラウザーのひな型を、Excel出力で同期的に読み込めるストリームへ移します。</summary>
    static async Task<MemoryStream> ReadTemplateAsync(IBrowserFile file)
    {
        using var source = file.OpenReadStream(file.Size);
        var template = new MemoryStream();
        await source.CopyToAsync(template);
        template.Position = 0;
        return template;
    }

    /// <summary>出力したExcelを読み始めからブラウザーに渡し、保存処理が完了するまで参照を保持します。</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "BL0016",
        Justification = "WebAssembly専用のダウンロードです。失敗時はBlazorのイベント境界へ例外を伝えます。")]
    async Task SaveAsync(Stream output)
    {
        output.Position = 0;
        using var stream = new DotNetStreamReference(output);
        await js.InvokeVoidAsync("downloadFileFromStream", "KizamuData.xlsx", stream);
    }
}
