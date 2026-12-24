using System.ComponentModel;
using System.Reflection;
using AwesomeAssertions;
using AwesomeAssertions.Common;

namespace Kizamu.ComponentModel.Tests.Generators;

/// <summary>属性を付けた宣言の違いに応じて、生成した型の実装と、プロパティの型・null許容性・アクセス範囲が保たれることと、recordの宣言を受け付けないことを検証します。生成するソース全体の体裁も一つの例で検証します。</summary>
public sealed class ObservablePropertyGeneratorTests
{
    /// <summary>基底クラスもインターフェースも書いていない型を、変更を通知する型として購読できることを確かめます。</summary>
    [Fact]
    public void 属性を付けたプロパティを持つ型にINotifyPropertyChangedを実装します()
    {
        GeneratedCodeInspection.Compile(
            """
            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """)
            .GeneratedType("Person")
            .Should().Implement<INotifyPropertyChanged>();
    }

    /// <summary>不変に扱うrecordへ誤って属性を付けた場合に、コンパイルの時点で気付けることを確かめます。</summary>
    [Fact]
    public void recordのプロパティに属性を付けるとコンパイルエラーになります()
    {
        var コンパイルする =
            () =>
                GeneratedCodeInspection.Compile(
                    """
                    public sealed partial record Person
                    {
                        [ObservableProperty]
                        public partial string FirstName { get; set; }
                    }
                    """);

        コンパイルする.Should().Throw<InvalidOperationException>().WithMessage("*CS0261*");
    }

    /// <summary>値型・参照型・ジェネリック型のどの宣言でも、プロパティの型が変わらないことを確かめます。</summary>
    /// <param name="declaredType">生成元のプロパティに書く型。</param>
    /// <param name="expected">生成後のプロパティに期待する型。</param>
    [Theory]
    [InlineData("int", typeof(int), Skip = "変更通知・プロパティの生成 12: このグループのRGRで、この番号のRedに着手するときに解除する")]
    [InlineData("Uri", typeof(Uri), Skip = "変更通知・プロパティの生成 13: このグループのRGRで、この番号のRedに着手するときに解除する")]
    [InlineData("IReadOnlyList<string>", typeof(IReadOnlyList<string>), Skip = "変更通知・プロパティの生成 14: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 宣言した型のプロパティを生成します(string declaredType, Type expected)
    {
        ArrangeValueProperty(declaredType).Should().Return(expected);
    }

    /// <summary>nullを許す宣言と許さない宣言の違いが、生成後のプロパティの読み書きの両方に残ることを確かめます。</summary>
    /// <param name="declaredType">生成元のプロパティに書く、null許容性を含む型。</param>
    /// <param name="expected">生成後のプロパティに期待するnull許容性。</param>
    [Theory]
    [InlineData("string?", NullabilityState.Nullable, Skip = "変更通知・プロパティの生成 15: このグループのRGRで、この番号のRedに着手するときに解除する")]
    [InlineData("string", NullabilityState.NotNull, Skip = "変更通知・プロパティの生成 16: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 宣言したnull許容性のプロパティを生成します(string declaredType, NullabilityState expected)
    {
        var property = ArrangeValueProperty(declaredType);

        property.Should().NotBeNull();
        var nullability = new NullabilityInfoContext().Create(property);
        nullability.ReadState.Should().Be(expected);
        nullability.WriteState.Should().Be(expected);
    }

    /// <summary>setだけをprivateにした宣言が、生成後も外から読めて、外からは設定できないことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 17: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 型の中だけで設定できるプロパティを外から設定できないまま生成します()
    {
        var property =
            GeneratedCodeInspection.Compile(
                """
                public sealed partial class Person
                {
                    [ObservableProperty]
                    public partial string FirstName { get; private set; }
                }
                """)
                .GeneratedType("Person")
                .GetProperty("FirstName");

        property.Should().BeReadable(CSharpAccessModifier.Public);
        property.Should().BeWritable(CSharpAccessModifier.Private);
    }

    /// <summary>同じアセンブリだけに見せる宣言が、生成後も読み書きの両方でpublicにならないことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 18: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 同じアセンブリだけに見せるプロパティのアクセス範囲を保って生成します()
    {
        var property =
            GeneratedCodeInspection.Compile(
                """
                public sealed partial class Person
                {
                    [ObservableProperty]
                    internal partial string FirstName { get; set; }
                }
                """)
                .GeneratedType("Person")
                .GetProperty("FirstName", BindingFlags.Instance | BindingFlags.NonPublic);

        property.Should().BeReadable(CSharpAccessModifier.Internal);
        property.Should().BeWritable(CSharpAccessModifier.Internal);
    }

    /// <summary>同じアセンブリだけに見せる型の宣言にも、変更を通知する型としての実装が加わることを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 19: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 同じアセンブリだけに見せる型にもINotifyPropertyChangedを実装します()
    {
        GeneratedCodeInspection.Compile(
            """
            internal sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """)
            .GeneratedType("Person")
            .Should().Implement<INotifyPropertyChanged>();
    }

    /// <summary>名前空間だけが異なる二つの型を同時に使っても、互いの生成を妨げないことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 20: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 別々の名前空間にある同名の型のどちらにもINotifyPropertyChangedを実装します()
    {
        var assembly =
            GeneratedCodeInspection.Compile(
                """
                namespace Contacts
                {
                    public sealed partial class Person
                    {
                        [ObservableProperty]
                        public partial string FirstName { get; set; }
                    }
                }

                namespace Employees
                {
                    public sealed partial class Person
                    {
                        [ObservableProperty]
                        public partial string FirstName { get; set; }
                    }
                }
                """);

        assembly.GeneratedType("Contacts.Person").Should().Implement<INotifyPropertyChanged>();
        assembly.GeneratedType("Employees.Person").Should().Implement<INotifyPropertyChanged>();
    }

    /// <summary>生成するソースが、字下げ・空行・改行まで含めて読める形で出力されることを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 21: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 属性を付けたプロパティから字下げと空行を整えたCSharpソースを生成します()
    {
        GeneratedCodeInspection.GenerateSource(
            """
            public sealed partial class Person
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(FullName))]
                public partial string FirstName { get; set; }

                public string FullName => $"山田 {FirstName}";
            }
            """)
            .Should().Be(
                """
                #nullable enable
                using Kizamu.ComponentModel;

                partial class Person : global::System.ComponentModel.INotifyPropertyChanged
                {
                    public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

                    public partial string FirstName
                    {
                        get => field;
                        set => this.SetProperty(ref field, value, PropertyChanged, ["FullName"]);
                    }
                }

                """);
    }

    /// <summary>指定した型の <c>Value</c> プロパティに属性を付けた <c>Sample</c> を生成し、そのプロパティを用意します。</summary>
    /// <param name="declaredType">生成元のプロパティに書く型。</param>
    /// <returns>生成後の型の <c>Value</c> プロパティ。公開プロパティがなければ <see langword="null"/>。</returns>
    /// <exception cref="InvalidOperationException">生成またはコンパイルに失敗した場合。</exception>
    static PropertyInfo? ArrangeValueProperty(string declaredType) =>
        GeneratedCodeInspection.Compile(
            $$"""
            public sealed partial class Sample
            {
                [ObservableProperty]
                public partial {{declaredType}} Value { get; set; }
            }
            """)
            .GeneratedType("Sample")
            .GetProperty("Value");
}
