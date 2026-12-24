using System.ComponentModel;
using System.Reflection;
using AwesomeAssertions;
using AwesomeAssertions.Common;

namespace Kizamu.ComponentModel.Tests.Generators;

/// <summary>属性を付けた宣言から生成したプロパティが、値の保持と変更の通知を行い、宣言した契約を保つことを検証します。</summary>
public sealed class ObservablePropertyGeneratorTests
{
    /// <summary>基底クラスもインターフェースも書いていない型を、変更を通知する型として購読できることを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 1: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 属性を付けたプロパティを持つ型にINotifyPropertyChangedを実装します()
    {
        GeneratedCodeInspection.Compile("""
            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """)
            .GeneratedType("Person")
            .Should().Implement<INotifyPropertyChanged>();
    }

    /// <summary>本体を書いていないプロパティが、設定した値を保持することを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 2: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロパティに設定した値を取得できます()
    {
        var (tested, _) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """);

        tested.FirstName = "花子";

        string firstName = tested.FirstName;
        firstName.Should().Be("花子");
    }

    /// <summary>生成したプロパティの名前が、値の変更とともに購読者へ届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 3: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 値を変えるとプロパティの変更を通知します()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """);

        tested.FirstName = "花子";

        notified.Should().Equal("FirstName");
    }

    /// <summary>一度変えた値と等しい値を続けて設定しても、最初の変更だけが購読者へ届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 4: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と等しい値を設定しても変更を通知しません()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """);

        tested.FirstName = "花子";
        tested.FirstName = "花子";

        notified.Should().Equal("FirstName");
    }

    /// <summary>通知の中で生成したプロパティを読む購読者が、変更前の値を受け取らないことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 5: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 変更の通知を受けた時点で更新後の値を取得できます()
    {
        var (tested, _) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """);

        var 通知時の名前 = new List<string>();
        INotifyPropertyChanged source = tested;
        source.PropertyChanged += (_, _) => 通知時の名前.Add(tested.FirstName);

        tested.FirstName = "花子";

        通知時の名前.Should().Equal("花子");
    }

    /// <summary>属性で示した氏名の変更が、名前自身の変更に続けて購読者へ届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 6: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 値を変えると連動するプロパティの変更も通知します()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(FullName))]
                public partial string FirstName { get; set; }

                public string FullName => $"山田 {FirstName}";
            }
            """);

        tested.FirstName = "花子";

        notified.Should().Equal("FirstName", "FullName");
    }

    /// <summary>一つのプロパティに重ねて付けた属性のすべてが、付けた順で通知に反映されることを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 7: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 値を変えると複数の連動するプロパティの変更も属性を付けた順に通知します()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Greeting))]
                [NotifyPropertyChangedFor(nameof(FullName))]
                public partial string FirstName { get; set; }

                public string FullName => $"山田 {FirstName}";

                public string Greeting => $"こんにちは、{FirstName}さん";
            }
            """);

        tested.FirstName = "花子";

        notified.Should().Equal("FirstName", "Greeting", "FullName");
    }

    /// <summary>一度変えた値と等しい値を続けて設定しても、連動するプロパティの通知が増えないことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 8: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と等しい値を設定しても連動するプロパティの変更を通知しません()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(FullName))]
                public partial string FirstName { get; set; }

                public string FullName => $"山田 {FirstName}";
            }
            """);

        tested.FirstName = "花子";
        tested.FirstName = "花子";

        notified.Should().Equal("FirstName", "FullName");
    }

    /// <summary>同じ型に生成した二つのプロパティが、それぞれ自身の名前だけを通知することを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 9: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 複数のプロパティを持つ型では値を変えたプロパティの変更だけを通知します()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }

                [ObservableProperty]
                public partial int Age { get; set; }
            }
            """);

        tested.Age = 21;
        tested.FirstName = "花子";

        notified.Should().Equal("Age", "FirstName");
    }

    /// <summary>classと同じ属性の付け方で、recordのプロパティの変更も購読者へ届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 10: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 属性を付けたプロパティの変更をrecordでも通知します()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            public sealed partial record Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """);

        tested.FirstName = "花子";

        notified.Should().Equal("FirstName");
    }

    /// <summary>名前空間に属する型の宣言に対しても、同じ型の続きとして本体が生成されることを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 11: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 名前空間の中の型でも値を変えるとプロパティの変更を通知します()
    {
        var (tested, notified) = GeneratedCodeInspection.Observe("""
            namespace Contacts;

            public sealed partial class Person
            {
                [ObservableProperty]
                public partial string FirstName { get; set; }
            }
            """);

        tested.FirstName = "花子";

        notified.Should().Equal("FirstName");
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
        GeneratedCodeInspection.Compile($$"""
            public sealed partial class Sample
            {
                [ObservableProperty]
                public partial {{declaredType}} Value { get; set; }
            }
            """)
            .GeneratedType("Sample")
            .GetProperty("Value")
            .Should().Return(expected);
    }

    /// <summary>nullを許す宣言と許さない宣言の違いが、生成後のプロパティの読み書きの両方に残ることを確かめます。</summary>
    /// <param name="declaredType">生成元のプロパティに書く、null許容性を含む型。</param>
    /// <param name="expected">生成後のプロパティに期待するnull許容性。</param>
    [Theory]
    [InlineData("string?", NullabilityState.Nullable, Skip = "変更通知・プロパティの生成 15: このグループのRGRで、この番号のRedに着手するときに解除する")]
    [InlineData("string", NullabilityState.NotNull, Skip = "変更通知・プロパティの生成 16: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 宣言したnull許容性のプロパティを生成します(string declaredType, NullabilityState expected)
    {
        var property =
            GeneratedCodeInspection.Compile($$"""
                public sealed partial class Sample
                {
                    [ObservableProperty]
                    public partial {{declaredType}} Value { get; set; }
                }
                """)
                .GeneratedType("Sample")
                .GetProperty("Value");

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
            GeneratedCodeInspection.Compile("""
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
            GeneratedCodeInspection.Compile("""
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
        GeneratedCodeInspection.Compile("""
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
        var assembly = GeneratedCodeInspection.Compile("""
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
}
