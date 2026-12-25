using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kizamu.ComponentModel.Generators;

/// <summary>ObservableProperty属性の付いたpartialプロパティの本体と、それを宣言する型の変更通知の実装を生成します。</summary>
/// <remarks>
/// 宣言する型ごとに一つのソースを出力します。ソースには <c>System.ComponentModel.INotifyPropertyChanged</c> の実装、<c>PropertyChanged</c> イベント、
/// 属性の付いたすべてのプロパティの本体を含みます。プロパティの本体は、<c>field</c> キーワードで示す自動のバッキングフィールドに値を保持し、設定時は <c>NotifyPropertyChangedExtensions.SetProperty</c> で値を更新して変更を通知します。
/// <c>NotifyPropertyChangedFor</c> 属性で指定した連動するプロパティは、付けた順に、プロパティ自身の変更に続けて通知します。
/// recordには対応せず、属性を付けるとコンパイルエラーになります。
/// 現在は、class以外の型、入れ子のclass、ジェネリックclassには対応していません。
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
    /// <remarks>属性の付いたプロパティごとに本体のソースを組み立て、宣言する型の名前空間と名前でまとめて、型ごとに一つのソースを出力します。連動するプロパティは <c>NotifyPropertyChangedFor</c> 属性の付いた順に集めます。</remarks>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var properties =
            context.SyntaxProvider.ForAttributeWithMetadataName(
                ObservablePropertyAttributeName,
                predicate: static (node, _) => node is PropertyDeclarationSyntax,
                transform: static (target, _) =>
                {
                    var property = (IPropertySymbol)target.TargetSymbol;
                    var containingNamespace = property.ContainingType.ContainingNamespace;
                    return (
                        TypeNamespace: containingNamespace.IsGlobalNamespace ? null : containingNamespace.ToDisplayString(),
                        TypeName: property.ContainingType.Name,
                        PropertySource: BuildPropertySource(property));
                });

        var types =
            properties.Collect().SelectMany(
                static (collected, _) =>
                    from property in collected
                    group property.PropertySource by (property.TypeNamespace, property.TypeName) into sources
                    select (
                        sources.Key.TypeNamespace,
                        sources.Key.TypeName,
                        PropertySources: sources.Aggregate(JoinWithBlankLine)));

        context.RegisterSourceOutput(
            types,
            static (productionContext, type) =>
                productionContext.AddSource(
                    HintName(type.TypeNamespace, type.TypeName),
                    BuildTypeSource(type.TypeNamespace, type.TypeName, type.PropertySources)));
    }

    /// <summary>型ごとの生成ソースを識別するファイル名を組み立てます。</summary>
    /// <param name="typeNamespace">宣言する型の名前空間。グローバル名前空間の型では <see langword="null"/>。</param>
    /// <param name="typeName">宣言する型の名前。</param>
    /// <returns>型名に <c>.ObservableProperty.g.cs</c> を付けたファイル名。名前空間があれば、型名の前に名前空間とピリオドを付けます。</returns>
    static string HintName(string? typeNamespace, string typeName)
    {
        var qualifiedName = typeNamespace is null ? typeName : $"{typeNamespace}.{typeName}";
        return $"{qualifiedName}.ObservableProperty.g.cs";
    }

    /// <summary>二つのプロパティの本体のソースを、空行一つを挟んでつなぎます。</summary>
    /// <param name="first">前に置くソース。</param>
    /// <param name="next">後に置くソース。</param>
    /// <returns><paramref name="first"/>、空行、<paramref name="next"/> の順に並べたソース。</returns>
    static string JoinWithBlankLine(string first, string next) =>
        $$"""
        {{first}}

        {{next}}
        """;

    /// <summary>プロパティと連動するプロパティの名前を、生成するソースに書く文字列リテラルの並びにします。</summary>
    /// <param name="property"><c>ObservableProperty</c> 属性の付いたプロパティ。</param>
    /// <returns><c>NotifyPropertyChangedFor</c> 属性で指定した名前の文字列リテラルを、付けた順にコンマで区切った文字列。指定がなければ空文字列。</returns>
    static string LinkedPropertyNameLiterals(IPropertySymbol property) =>
        string.Join(
            ", ",
            from attribute in property.GetAttributes()
            where attribute.AttributeClass?.ToDisplayString() == NotifyPropertyChangedForAttributeName
            select SyntaxFactory.Literal((string)attribute.ConstructorArguments.Single().Value!).ToFullString());

    /// <summary>一つのプロパティについて、宣言する型の partial な宣言の中に置く本体のソースを組み立てます。型の宣言と変更通知の実装は含みません。</summary>
    /// <param name="property"><c>ObservableProperty</c> 属性の付いたプロパティ。</param>
    /// <returns>型の宣言の中に置く深さに字下げした、プロパティの本体のソース。末尾に改行はありません。プロパティには宣言したアクセス修飾子を付け、設定アクセサーがプロパティより狭い範囲に宣言されていれば、その修飾子も付けます。</returns>
    static string BuildPropertySource(IPropertySymbol property)
    {
        var accessibility = SyntaxFacts.GetText(property.DeclaredAccessibility);
        var typeText = property.Type.ToDisplayString();
        var setterModifier = SetterAccessibilityKeyword(property);
        var linkedNames = LinkedPropertyNameLiterals(property);
        return $$"""
                {{accessibility}} partial {{typeText}} {{property.Name}}
                {
                    get => field;
                    {{setterModifier}}set => this.SetProperty(ref field, value, PropertyChanged, [{{linkedNames}}]);
                }
            """;
    }

    /// <summary>設定アクセサーがプロパティと異なるアクセス修飾子を宣言していれば、その修飾子と空白を返します。</summary>
    /// <param name="property"><c>ObservableProperty</c> 属性の付いたプロパティ。</param>
    /// <returns>設定アクセサーに書かれたアクセス修飾子と空白。プロパティと同じ修飾子の場合や、修飾子を書いていない場合は空文字列。</returns>
    static string SetterAccessibilityKeyword(IPropertySymbol property) =>
        property.SetMethod?.DeclaredAccessibility is { } accessibility && accessibility != property.DeclaredAccessibility
            ? $"{SyntaxFacts.GetText(accessibility)} "
            : "";

    /// <summary>宣言する型の名前空間を、生成するソースで同じ名前空間に置くための宣言を組み立てます。</summary>
    /// <param name="typeNamespace">宣言する型の名前空間。グローバル名前空間の型では <see langword="null"/>。</param>
    /// <returns>名前空間があれば、ファイルスコープの <c>namespace</c> 宣言と改行。なければ空文字列。</returns>
    static string NamespaceDeclaration(string? typeNamespace) =>
        typeNamespace is null
            ? ""
            : $$"""
              namespace {{typeNamespace}};

              """;

    /// <summary>宣言する型について、<c>INotifyPropertyChanged</c> の実装、<c>PropertyChanged</c> イベント、プロパティの本体を含む partial な宣言のソースを組み立てます。</summary>
    /// <param name="typeNamespace">宣言する型の名前空間。グローバル名前空間の型では <see langword="null"/>。</param>
    /// <param name="typeName">変更通知を実装する型の名前。</param>
    /// <param name="propertySources">この型のプロパティの本体のソースを、空行で区切って並べたもの。</param>
    /// <returns>生成するC#ソースの本文。末尾は改行一つで終わります。</returns>
    static string BuildTypeSource(string? typeNamespace, string typeName, string propertySources) =>
        $$"""
        #nullable enable
        using Kizamu.ComponentModel;

        {{NamespaceDeclaration(typeNamespace)}}partial class {{typeName}} : global::System.ComponentModel.INotifyPropertyChanged
        {
            public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        {{propertySources}}
        }

        """;
}
