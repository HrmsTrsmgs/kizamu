using System.Net;
using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.JSInterop;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

/// <summary>Excel出力の画面テストとViewModelテストに共通する配信と保存の代役を用意します。</summary>
static class ExcelExportTestSupport
{
    /// <summary>静的配信先への要求に、テスト出力に配置された標準ひな型を返します。</summary>
    public static HttpClient Arrange標準Excelひな型を配信するクライアント(Mock<HttpMessageHandler> handler)
    {
        handler.RespondWith((request, _) => Task.FromResult(
            request.Method == HttpMethod.Get && request.RequestUri?.AbsolutePath == "/templates/KizamuData.xlsx"
                ? new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StreamContent(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx")))
                }
                : new HttpResponseMessage(HttpStatusCode.NotFound)));
        return new(handler.Object) { BaseAddress = new("http://localhost/") };
    }

    /// <summary>出力を操作し、ブラウザーの保存完了を返す前にファイル名とExcelの内容を受け取ります。</summary>
    public static async Task<(string FileName, byte[] Content)> Excelをダウンロードする(BunitJSInterop js, Func<Task> download)
    {
        var cancellationToken = Xunit.TestContext.Current.CancellationToken;
        var ブラウザーに渡った呼び出し = new TaskCompletionSource<JSRuntimeInvocation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ダウンロード = js.SetupVoid("downloadFileFromStream", it =>
        {
            ブラウザーに渡った呼び出し.TrySetResult(it);
            return true;
        });
        var 操作 = download();

        try
        {
            var 先に完了した処理 = await Task.WhenAny(ブラウザーに渡った呼び出し.Task, 操作).WaitAsync(cancellationToken);
            先に完了した処理.Should().BeSameAs(ブラウザーに渡った呼び出し.Task, "ブラウザーへの受け渡しを開始してから出力操作が完了するため");
            var 引数 = (await ブラウザーに渡った呼び出し.Task).Arguments;
            var ファイル名 = 引数[0].Should().BeOfType<string>().Which;
            ファイル名.Should().EndWith(".xlsx");
            var ファイル = 引数[1].Should().BeOfType<DotNetStreamReference>().Which;
            using var 内容 = new MemoryStream();
            await ファイル.Stream.CopyToAsync(内容, cancellationToken);
            return (ファイル名, 内容.ToArray());
        }
        finally
        {
            ダウンロード.SetVoidResult();
            await 操作.WaitAsync(cancellationToken);
        }
    }
}
