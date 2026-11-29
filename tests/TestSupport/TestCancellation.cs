namespace Kizamu.TestSupport;

/// <summary>テスト実行コンテキストへの依存を集約します。</summary>
public static class TestCancellation
{
    /// <summary>呼び出し時のテストコンテキストからキャンセルトークンを取得します。</summary>
    public static CancellationToken CancellationToken => TestContext.Current.CancellationToken;
}
