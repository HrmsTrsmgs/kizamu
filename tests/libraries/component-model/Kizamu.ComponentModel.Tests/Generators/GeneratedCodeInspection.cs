using System.ComponentModel;
using System.Reflection;
using Kizamu.ComponentModel.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Kizamu.ComponentModel.Tests.Generators;

/// <summary>テストに書いた宣言を生成器に通し、生成したソースとそのファイル名、生成後の型と通知を観測するための入口を提供します。</summary>
static class GeneratedCodeInspection
{
    /// <summary>生成元の宣言に毎回必要なusingです。生成されたコードには適用されません。</summary>
    const string Usings =
        """
        using System;
        using System.Collections.Generic;
        using Kizamu.ComponentModel;
        """;

    /// <summary>警告もエラーとして扱うコンパイルの条件です。</summary>
    /// <remarks>
    /// null許容性などの食い違いは警告で報告されるため、警告もエラーにします。次のものは生成結果の誤りを表さないため除きます。
    /// CS9264は、生成元の宣言が非nullのプロパティに初期値を与えていないことへの警告です。
    /// </remarks>
    static readonly CSharpCompilationOptions options =
        new(
            OutputKind.DynamicallyLinkedLibrary,
            generalDiagnosticOption: ReportDiagnostic.Error,
            specificDiagnosticOptions:
                [
                    new("CS9264", ReportDiagnostic.Suppress)
                ],
            nullableContextOptions: NullableContextOptions.Enable);

    /// <summary>テストの実行環境が参照できる、標準ライブラリと属性を含むアセンブリです。</summary>
    static readonly IReadOnlyList<MetadataReference> references =
        [
            ..
                from path in ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator)
                select MetadataReference.CreateFromFile(path)
        ];

    /// <summary>宣言した唯一の公開型を生成器に通して作り、通知の観測を始めます。</summary>
    /// <param name="declaration">引数なしで作れる公開型を一つだけ含む、生成元の宣言。</param>
    /// <returns>生成したメンバーを直接操作できるオブジェクトと、以後に通知されたプロパティ名を順に加える一覧。</returns>
    /// <exception cref="InvalidOperationException">生成またはコンパイルに失敗した場合。メッセージに診断を含みます。</exception>
    /// <exception cref="InvalidCastException">生成後の型が変更を通知する型ではない場合。</exception>
    internal static (dynamic Tested, IReadOnlyList<string?> Notified) Observe(string declaration)
    {
        var tested = Activator.CreateInstance(Compile(declaration).ExportedTypes.Single())!;
        var notified = new List<string?>();
        ((INotifyPropertyChanged)tested).PropertyChanged += (_, e) => notified.Add(e.PropertyName);
        return (tested, notified);
    }

    /// <summary>宣言を生成器に通し、生成されたコードと合わせてコンパイルします。</summary>
    /// <param name="declaration">usingを除いた生成元の宣言。</param>
    /// <returns>宣言した型を含む、読み込み済みのアセンブリ。</returns>
    /// <exception cref="InvalidOperationException">生成またはコンパイルでエラーか警告が報告された場合。メッセージに診断を含みます。</exception>
    internal static Assembly Compile(string declaration)
    {
        CSharpGeneratorDriver
            .Create(new ObservablePropertyGenerator())
            .RunGeneratorsAndUpdateCompilation(
                CreateCompilation(declaration),
                out var compilation,
                out var generationDiagnostics);

        using var stream = new MemoryStream();
        var errors =
            from diagnostic in generationDiagnostics.Concat(compilation.Emit(stream).Diagnostics)
            where diagnostic.Severity == DiagnosticSeverity.Error
            select diagnostic.ToString();
        return errors.ToArray() is [_, ..] messages
            ? throw new InvalidOperationException(string.Join(Environment.NewLine, messages))
            : Assembly.Load(stream.ToArray());
    }

    /// <summary>宣言を生成器に通し、生成されたソースの全文を取得します。生成されたコードはコンパイルしません。</summary>
    /// <param name="declaration">usingを除いた生成元の宣言。生成されるソースが一つになるものを指定します。</param>
    /// <returns>改行と字下げを含む、生成されたソースの全文。</returns>
    /// <exception cref="InvalidOperationException">生成されたソースが一つではない場合。</exception>
    internal static string GenerateSource(string declaration) =>
        GenerateSingleSourceResult(declaration).SourceText.ToString();

    /// <summary>宣言を生成器に通し、生成されたソースのファイル名を取得します。生成されたコードはコンパイルしません。</summary>
    /// <param name="declaration">usingを除いた生成元の宣言。生成されるソースが一つになるものを指定します。</param>
    /// <returns>生成器がソースを追加するときに指定したhintName。</returns>
    /// <exception cref="InvalidOperationException">生成されたソースが一つではない場合。</exception>
    internal static string GenerateHintName(string declaration) =>
        GenerateSingleSourceResult(declaration).HintName;

    /// <summary>宣言を生成器に通し、生成された唯一のソースを取り出します。</summary>
    /// <param name="declaration">usingを除いた生成元の宣言。</param>
    /// <returns>生成されたソースの本文とファイル名を持つ結果。</returns>
    /// <exception cref="InvalidOperationException">生成されたソースが一つではない場合。</exception>
    static GeneratedSourceResult GenerateSingleSourceResult(string declaration) =>
        CSharpGeneratorDriver
            .Create(new ObservablePropertyGenerator())
            .RunGenerators(CreateCompilation(declaration))
            .GetRunResult()
            .Results
            .Single()
            .GeneratedSources
            .Single();

    /// <summary>テストに書いた宣言にusingを加えて、生成器に通す前のコンパイルを作ります。</summary>
    /// <param name="declaration">usingを除いた生成元の宣言。</param>
    /// <returns>呼び出しごとに異なる名前を持つコンパイル。</returns>
    static CSharpCompilation CreateCompilation(string declaration) =>
        CSharpCompilation.Create(
            $"Kizamu.ComponentModel.Generated.{Guid.NewGuid():N}",
            [CSharpSyntaxTree.ParseText($"{Usings}\n{declaration}")],
            references,
            options);

    /// <summary>コンパイルした結果から、テストに書いた型を名前で取り出すための拡張です。</summary>
    /// <param name="self">宣言と生成されたコードをコンパイルしたアセンブリ。</param>
    extension(Assembly self)
    {
        /// <summary>宣言した型の生成後の姿を取得します。</summary>
        /// <param name="typeName">名前空間を含む型名。</param>
        /// <returns>生成されたメンバーを含む型。</returns>
        /// <exception cref="InvalidOperationException">指定した名前の型がない場合。</exception>
        internal Type GeneratedType(string typeName) =>
            self.GetType(typeName) ?? throw new InvalidOperationException($"{typeName} が見つかりません。");
    }
}
