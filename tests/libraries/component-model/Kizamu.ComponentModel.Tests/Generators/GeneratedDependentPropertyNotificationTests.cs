using AwesomeAssertions;

namespace Kizamu.ComponentModel.Tests.Generators;

/// <summary>生成したプロパティの値を変えると、属性で指定した連動するプロパティの変更も通知されることを検証します。</summary>
public sealed class GeneratedDependentPropertyNotificationTests
{
    /// <summary>既定の宣言である、FirstNameの連動先にFullName一つを指定したPersonから生成した対象です。</summary>
    readonly dynamic tested;

    /// <summary>既定の対象が通知したプロパティ名を、通知された順に保持します。</summary>
    readonly IReadOnlyList<string?> notified;

    /// <summary>テストごとに既定の対象を作り直し、通知の観測を始めます。</summary>
    public GeneratedDependentPropertyNotificationTests() =>
        (tested, notified) =
            GeneratedCodeInspection.Observe("""
                public sealed partial class Person
                {
                    [ObservableProperty]
                    [NotifyPropertyChangedFor(nameof(FullName))]
                    public partial string FirstName { get; set; }

                    public string FullName => $"山田 {FirstName}";
                }
                """);

    /// <summary>属性で示した氏名の変更が、名前自身の変更に続けて購読者へ届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・プロパティの生成 6: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 値を変えると連動するプロパティの変更も通知します()
    {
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
        tested.FirstName = "花子";
        tested.FirstName = "花子";

        notified.Should().Equal("FirstName", "FullName");
    }
}
