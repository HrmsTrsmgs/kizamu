using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kizamu.ComponentModel.Generators;

/// <summary>ObservableProperty属性の付いたpartialプロパティの本体と、それを宣言する型の変更通知の実装を生成します。</summary>
/// <remarks>
/// 宣言する型ごとに、<c>System.ComponentModel.INotifyPropertyChanged</c> の実装と <c>PropertyChanged</c> イベントを一度だけ出力します。
/// 属性の付いたプロパティごとに、そのプロパティの本体を出力します。プロパティの本体は、<c>field</c> キーワードで示す自動のバッキングフィールドに値を保持し、設定時は <c>NotifyPropertyChangedExtensions.SetProperty</c> で値を更新して変更を通知します。
/// <c>NotifyPropertyChangedFor</c> 属性で指定した連動するプロパティは、付けた順に、プロパティ自身の変更に続けて通知します。
/// 現在は、名前空間の中の型・class以外の型には対応していません。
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
    /// <remarks>属性の付いたプロパティごとに、プロパティの本体のソースを出力します。宣言する型ごとに、変更通知の実装のソースを一度だけ出力します。連動するプロパティは <c>NotifyPropertyChangedFor</c> 属性の付いた順に集めます。</remarks>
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
                    LinkedPropertyNameLiterals: LinkedPropertyNameLiterals(property));
            });

        context.RegisterSourceOutput(properties, static (productionContext, property) =>
            productionContext.AddSource(
                $"{property.TypeName}.{property.PropertyName}.ObservableProperty.g.cs",
                BuildPropertySource(
                    property.TypeName,
                    property.PropertyName,
                    property.Accessibility,
                    property.TypeText,
                    property.LinkedPropertyNameLiterals)));

        var typeNames = properties.Select(static (property, _) => property.TypeName).Collect();
        context.RegisterSourceOutput(typeNames, static (productionContext, names) =>
        {
            foreach (var typeName in names.Distinct())
            {
                productionContext.AddSource(
                    $"{typeName}.NotifyPropertyChanged.g.cs",
                    BuildNotifyPropertyChangedSource(typeName));
            }
        });
    }

    /// <summary>プロパティと連動するプロパティの名前を、生成するソースに書く文字列リテラルの並びにします。</summary>
    /// <param name="property"><c>ObservableProperty</c> 属性の付いたプロパティ。</param>
    /// <returns><c>NotifyPropertyChangedFor</c> 属性で指定した名前の文字列リテラルを、付けた順にコンマで区切った文字列。指定がなければ空文字列。</returns>
    static string LinkedPropertyNameLiterals(IPropertySymbol property) =>
        string.Join(
            ", ",
            from attribute in property.GetAttributes()
            where attribute.AttributeClass?.ToDisplayString() == NotifyPropertyChangedForAttributeName
            select SyntaxFactory.Literal((string)attribute.ConstructorArguments.Single().Value!).ToFullString());

    /// <summary>一つのプロパティについて、宣言する型の partial な宣言の一部となる本体のソースを組み立てます。型の宣言と変更通知の実装は含みません。</summary>
    /// <param name="typeName">プロパティを宣言する型の名前。</param>
    /// <param name="propertyName">プロパティの名前。</param>
    /// <param name="accessibility">プロパティのアクセス範囲を表すキーワード。</param>
    /// <param name="typeText">プロパティの型の表示。</param>
    /// <param name="linkedPropertyNameLiterals">値の変更に続けて通知する連動するプロパティの名前の、文字列リテラルの並び。<c>SetProperty</c> の連動する名前の配列の要素になります。連動するプロパティがなければ空文字列です。</param>
    /// <returns>生成するC#ソースの本文。</returns>
    static string BuildPropertySource(
        string typeName,
        string propertyName,
        string accessibility,
        string typeText,
        string linkedPropertyNameLiterals) =>
        $$"""
        #nullable enable
        using Kizamu.ComponentModel;
        partial class {{typeName}}
        {
            {{accessibility}} partial {{typeText}} {{propertyName}}
            {
                get => field;
                set => this.SetProperty(ref field, value, PropertyChanged, [{{linkedPropertyNameLiterals}}]);
            }
        }
        """;

    /// <summary>宣言する型について、<c>INotifyPropertyChanged</c> の実装と <c>PropertyChanged</c> イベントを含む partial な宣言のソースを組み立てます。</summary>
    /// <param name="typeName">変更通知を実装する型の名前。同じ型のプロパティの数に関係なく、一度だけ出力します。</param>
    /// <returns>生成するC#ソースの本文。</returns>
    static string BuildNotifyPropertyChangedSource(string typeName) =>
        $$"""
        #nullable enable
        partial class {{typeName}} : global::System.ComponentModel.INotifyPropertyChanged
        {
            public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        }
        """;
}
