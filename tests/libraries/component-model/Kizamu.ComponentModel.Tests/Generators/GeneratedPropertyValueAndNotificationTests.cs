using System.ComponentModel;
using AwesomeAssertions;

namespace Kizamu.ComponentModel.Tests.Generators;

/// <summary>生成したプロパティが、設定した値を保持し、値を変えたプロパティの変更を通知することを検証します。</summary>
public sealed class GeneratedPropertyValueAndNotificationTests
{
    /// <summary>既定の宣言である、FirstNameだけを持つPersonから生成した対象です。</summary>
    readonly dynamic tested;

    /// <summary>既定の対象が通知したプロパティ名を、通知された順に保持します。</summary>
    readonly IReadOnlyList<string?> notified;

    /// <summary>テストごとに既定の対象を作り直し、通知の観測を始めます。</summary>
    public GeneratedPropertyValueAndNotificationTests() =>
        (tested, notified) =
            GeneratedCodeInspection.Observe("""
                public sealed partial class Person
                {
                    [ObservableProperty]
                    public partial string FirstName { get; set; }
                }
                """);

    /// <summary>本体を書いていないプロパティが、設定した値を保持することを確かめます。</summary>
    [Fact]
    public void プロパティに設定した値を取得できます()
    {
        tested.FirstName = "花子";

        string firstName = tested.FirstName;
        firstName.Should().Be("花子");
    }

    /// <summary>生成したプロパティの名前が、値の変更とともに購読者へ届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 3: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 値を変えるとプロパティの変更を通知します()
    {
        tested.FirstName = "花子";

        notified.Should().Equal("FirstName");
    }

    /// <summary>一度変えた値と等しい値を続けて設定しても、最初の変更だけが購読者へ届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 4: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と等しい値を設定しても変更を通知しません()
    {
        tested.FirstName = "花子";
        tested.FirstName = "花子";

        notified.Should().Equal("FirstName");
    }

    /// <summary>通知の中で生成したプロパティを読む購読者が、変更前の値を受け取らないことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 5: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 変更の通知を受けた時点で更新後の値を取得できます()
    {
        var 通知時の名前 = new List<string>();
        INotifyPropertyChanged source = tested;
        source.PropertyChanged += (_, _) => 通知時の名前.Add(tested.FirstName);

        tested.FirstName = "花子";

        通知時の名前.Should().Equal("花子");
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
}
