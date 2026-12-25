using System.Globalization;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.Clockify;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.Clockify;

using static Kizamu.TestSupport.TestCancellation;

/// <summary>検証専用ワークスペースを使って、Clockifyの記録作成APIとの互換性を確認します。</summary>
/// <param name="output">作成した検証記録のIDを照合するための出力先。</param>
public sealed class ClockifyApiExternalContractTests(ITestOutputHelper output)
{
    /// <summary>終了済み区間を実際のClockifyに送信し、作成された記録のIDを受け取れることを確認します。</summary>
    [Fact(
        Explicit = true,
        Skip = "Clockify外部契約 1。実サービスに記録を作成するため、専用の検証環境を用意して手動確認するときだけ解除します。")]
    [Trait("Category", "Integration")]
    public async Task 検証専用のClockifyに終了済み区間を登録すると記録のIDが返ります()
    {
        var (transport, tested, workspaceId, projectId, startedAt) =
            ArrangeFor検証専用のClockifyに終了済み区間を登録すると記録のIDが返ります();
        using var connection = transport;
        var interval = (startedAt, startedAt.AddMinutes(5));

        var entryId = await tested.CreateTimeEntryAsync(workspaceId, interval, projectId, CancellationToken);

        entryId.Should().NotBeNullOrWhiteSpace();
        output.WriteLine("Clockifyの検証記録ID: {0}", entryId);
    }

    /// <summary>通信前に検証専用の接続先と固有の開始時刻を設定し、通信クライアントを準備します。</summary>
    /// <returns>呼び出し側が破棄する通信資源、検証対象、登録先、開始時刻。</returns>
    /// <exception cref="InvalidOperationException">必須設定が空か存在しない場合、または開始時刻の形式が不正な場合。</exception>
    static (HttpClient Transport, ClockifyApiClient Tested, string WorkspaceId, string ProjectId, DateTimeOffset StartedAt)
        ArrangeFor検証専用のClockifyに終了済み区間を登録すると記録のIDが返ります()
    {
        var apiKey = ReadRequiredSetting("KIZAMU_CLOCKIFY_SMOKE_API_KEY");
        var workspaceId = ReadRequiredSetting("KIZAMU_CLOCKIFY_SMOKE_WORKSPACE_ID");
        var projectId = ReadRequiredSetting("KIZAMU_CLOCKIFY_SMOKE_PROJECT_ID");
        if (!DateTimeOffset.TryParseExact(
            ReadRequiredSetting("KIZAMU_CLOCKIFY_SMOKE_START"),
            "yyyy-MM-dd'T'HH:mm:sszzz",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var startedAt))
        {
            throw new InvalidOperationException("KIZAMU_CLOCKIFY_SMOKE_START にオフセット付きの日時を設定してください。");
        }

        var transport =
            new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            {
                BaseAddress = new("https://api.clockify.me/"),
                Timeout = TimeSpan.FromSeconds(20)
            };
        return (transport, new(transport, apiKey), workspaceId, projectId, startedAt);
    }

    /// <summary>必須設定を値の出力なしで読み込みます。</summary>
    /// <param name="name">実行プロセスの環境変数名。</param>
    /// <returns>空白ではない設定値。</returns>
    /// <exception cref="InvalidOperationException">設定が存在しないか空白の場合。</exception>
    static string ReadRequiredSetting(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{name} を設定してください。");
        }

        return value;
    }
}
