using Kizamu.Frontend.Blazor.Infrastructure.DataExchange;
using Kizamu.Frontend.Blazor.Presentation;

namespace Kizamu.Frontend.Blazor.Client.DataExchange;

/// <summary>選択したExcelひな型を保持し、本人データのファイル出力を管理します。</summary>
/// <param name="openStandardTemplate">先頭から読み取れる標準ひな型を開く操作。返されたストリームはモデルが破棄します。</param>
/// <param name="save">ファイル名と先頭から読み取れる出力を受け取る操作。読み取り完了までタスクを完了せず、ストリームを破棄しません。</param>
sealed class ExcelExportViewModel(Func<Task<Stream>> openStandardTemplate, Func<string, Stream, Task> save)
{
    /// <summary>本人データの出力に使う選択済みのExcelひな型を開く操作です。</summary>
    Func<Stream>? selectedTemplate;

    /// <summary>次の出力時に開くひな型を選択します。選択時には開きません。</summary>
    /// <param name="openRead">先頭から読み取れるストリームを開く操作。返されたストリームはモデルが破棄します。</param>
    public void SelectTemplate(Func<Stream> openRead) => selectedTemplate = openRead;

    /// <summary>本人の記録とプロジェクトをひな型に出力し、渡された出力先の操作の完了を待ってストリームを破棄します。</summary>
    /// <param name="session">出力する本人のセッション。</param>
    /// <returns>出力先の操作が完了したときに完了するタスク。</returns>
    public async Task DownloadAsync(RecordingViewSession session)
    {
        var (records, projects) = await session.GetExportDataAsync();
        using var source = selectedTemplate is { } open ? open() : await openStandardTemplate();
        using var template = new MemoryStream();
        await source.CopyToAsync(template);
        template.Position = 0;
        using var output = new MemoryStream();
        ExcelTimeRecordExporter.Export(records, projects, template, output);
        output.Position = 0;
        await save("KizamuData.xlsx", output);
    }
}
