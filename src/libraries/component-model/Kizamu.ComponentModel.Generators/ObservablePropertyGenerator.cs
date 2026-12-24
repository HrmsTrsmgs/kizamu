using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kizamu.ComponentModel.Generators;

/// <summary>ObservableProperty属性の付いたpartialプロパティの本体と、それを宣言する型の変更通知の実装を生成します。</summary>
/// <remarks>
/// 属性の付いたプロパティごとに、宣言する型の partial な宣言を出力します。宣言には <c>System.ComponentModel.INotifyPropertyChanged</c> の実装と、
/// <c>PropertyChanged</c> イベントを含みます。プロパティの本体は、<c>field</c> キーワードで示す自動のバッキングフィールドに値を保持し、設定時は <c>NotifyPropertyChangedExtensions.SetProperty</c> で値を更新して変更を通知します。
/// <c>NotifyPropertyChangedFor</c> 属性で指定した連動するプロパティは、付けた順に、プロパティ自身の変更に続けて通知します。
/// 現在は、名前空間の中の型・class以外の型・同じ型の複数のプロパティには対応していません。
/// </remarks>
[Generator]
public sealed class ObservablePropertyGenerator : IIncrementalGenerator
{
    /// <summary>生成の対象とする属性の完全修飾名です。</summary>
    const string ObservablePropertyAttributeName = "Kizamu.ComponentModel.ObservablePropertyAttribute";

    /// <summary>連動して変更を通知するプロパティを指定する属性の完全修飾名です。</summary>
    const string NotifyPropertyChangedForAttributeName = "Kizamu.ComponentModel.NotifyPropertyChangedForAttribute";

    /// <summary>コンパイル対象の宣言から変更通知の実装を生成する処理を登録します。</summary>
    /// <param name="context">生成処理の登録先。</param>
    /// <remarks>属性の付いたプロパティごとに、宣言する型の partial な宣言とプロパティの本体のソースを出力します。連動するプロパティは <c>NotifyPropertyChangedFor</c> 属性の付いた順に集めます。</remarks>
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
                    TypeText: property.Type.ToDisplayString(),
                    LinkedPropertyNames: property.GetAttributes()
                        .Where(static attribute => attribute.AttributeClass?.ToDisplayString() == NotifyPropertyChangedForAttributeName)
                        .Select(static attribute => (string)attribute.ConstructorArguments[0].Value!)
                        .ToImmutableArray());
            });

        context.RegisterSourceOutput(properties, static (productionContext, property) =>
            productionContext.AddSource(
                $"{property.TypeName}.{property.PropertyName}.ObservableProperty.g.cs",
                BuildSource(
                    property.TypeName,
                    property.PropertyName,
                    property.Accessibility,
                    property.TypeText,
                    property.LinkedPropertyNames)));
    }

    /// <summary>一つのプロパティについて、宣言する型の partial な宣言と、プロパティの本体のソースを組み立てます。</summary>
    /// <param name="typeName">プロパティを宣言する型の名前。</param>
    /// <param name="propertyName">プロパティの名前。</param>
    /// <param name="accessibility">プロパティのアクセス範囲を表すキーワード。</param>
    /// <param name="typeText">プロパティの型の表示。</param>
    /// <param name="linkedPropertyNames">値の変更に続けて通知する連動するプロパティの名前。付けた順に並べ、<c>SetProperty</c> の連動する名前の配列として渡します。連動するプロパティがなければ空の配列を渡します。</param>
    /// <returns>生成するC#ソースの本文。</returns>
    static string BuildSource(
        string typeName,
        string propertyName,
        string accessibility,
        string typeText,
        ImmutableArray<string> linkedPropertyNames) =>
        $$"""
        #nullable enable
        using Kizamu.ComponentModel;
        partial class {{typeName}} : global::System.ComponentModel.INotifyPropertyChanged
        {
            public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

            {{accessibility}} partial {{typeText}} {{propertyName}}
            {
                get => field;
                set => this.SetProperty(ref field, value, PropertyChanged, [{{string.Join(", ", linkedPropertyNames.Select(static name => SyntaxFactory.Literal(name).ToFullString()))}}]);
            }
        }
        """;
}
