using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kizamu.ComponentModel.Generators;

/// <summary>ObservableProperty属性の付いたpartialプロパティの本体と、それを宣言する型の変更通知の実装を生成します。</summary>
/// <remarks>
/// 属性の付いたプロパティごとに、宣言する型の partial な宣言を出力します。宣言には <c>System.ComponentModel.INotifyPropertyChanged</c> の実装と、
/// <c>PropertyChanged</c> イベントを含みます。プロパティの本体は、まだ動作しない仮の本体として <c>NotImplementedException</c> を送出します。
/// 現在は、名前空間の中の型・class以外の型・同じ型の複数のプロパティには対応していません。
/// </remarks>
[Generator]
public sealed class ObservablePropertyGenerator : IIncrementalGenerator
{
    /// <summary>生成の対象とする属性の完全修飾名です。</summary>
    const string ObservablePropertyAttributeName = "Kizamu.ComponentModel.ObservablePropertyAttribute";

    /// <summary>コンパイル対象の宣言から変更通知の実装を生成する処理を登録します。</summary>
    /// <param name="context">生成処理の登録先。</param>
    /// <remarks>属性の付いたプロパティごとに、宣言する型の partial な宣言とプロパティの本体のソースを出力します。</remarks>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var properties = context.SyntaxProvider.ForAttributeWithMetadataName(
            ObservablePropertyAttributeName,
            predicate: static (node, _) => node is PropertyDeclarationSyntax,
            transform: static (target, _) =>
            {
                var property = (IPropertySymbol)target.TargetSymbol;
                return (
                    TypeName: property.ContainingType.Name,
                    PropertyName: property.Name,
                    Accessibility: SyntaxFacts.GetText(property.DeclaredAccessibility),
                    TypeText: property.Type.ToDisplayString());
            });

        context.RegisterSourceOutput(properties, static (productionContext, property) =>
            productionContext.AddSource($"{property.TypeName}.{property.PropertyName}.ObservableProperty.g.cs", BuildSource(property.TypeName, property.PropertyName, property.Accessibility, property.TypeText)));
    }

    /// <summary>一つのプロパティについて、宣言する型の partial な宣言と、プロパティの本体のソースを組み立てます。</summary>
    /// <param name="typeName">プロパティを宣言する型の名前。</param>
    /// <param name="propertyName">プロパティの名前。</param>
    /// <param name="accessibility">プロパティのアクセス範囲を表すキーワード。</param>
    /// <param name="typeText">プロパティの型の表示。</param>
    /// <returns>生成するC#ソースの本文。</returns>
    static string BuildSource(string typeName, string propertyName, string accessibility, string typeText)
    {
        var source = new StringBuilder();
        source.AppendLine("#nullable enable");
        source.AppendLine($"partial class {typeName} : global::System.ComponentModel.INotifyPropertyChanged");
        source.AppendLine("{");
        source.AppendLine("    public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;");
        source.AppendLine();
        source.AppendLine($"    {accessibility} partial {typeText} {propertyName}");
        source.AppendLine("    {");
        source.AppendLine("        get => throw new global::System.NotImplementedException();");
        source.AppendLine("        set => throw new global::System.NotImplementedException();");
        source.AppendLine("    }");
        source.AppendLine("}");
        return source.ToString();
    }
}
