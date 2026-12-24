using Microsoft.CodeAnalysis;

namespace Kizamu.ComponentModel.Generators;

/// <summary>ObservableProperty属性の付いたpartialプロパティの本体と、それを宣言する型の変更通知の実装を生成します。</summary>
/// <remarks>現在は未実装のため、何も生成しません。</remarks>
[Generator]
public sealed class ObservablePropertyGenerator : IIncrementalGenerator
{
    /// <summary>コンパイル対象の宣言から変更通知の実装を生成する処理を登録します。</summary>
    /// <param name="context">生成処理の登録先。</param>
    /// <remarks>現在は未実装のため、何も登録しません。</remarks>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
    }
}
