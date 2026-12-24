using System.ComponentModel;
using AwesomeAssertions;

namespace Kizamu.ComponentModel.Tests;

/// <summary>プロパティへの値の設定が、値の更新・戻り値・購読者への通知にどう反映されるかを検証します。</summary>
public sealed class NotifyPropertyChangedExtensionsTests
{
    /// <summary>20歳の山田太郎です。変更の通知は <see cref="notified"/> に記録されます。</summary>
    readonly Person tested = new();

    /// <summary>購読者が受け取ったプロパティ名を、通知された順に保持します。</summary>
    readonly List<string?> notified = [];

    /// <summary>テスト対象が通知したプロパティ名を観測できる前提を用意します。</summary>
    public NotifyPropertyChangedExtensionsTests()
    {
        tested.PropertyChanged += (_, e) => notified.Add(e.PropertyName);
    }

    /// <summary>初期値の20から21へ変えた年齢を、プロパティから読み取れることを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 1: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と異なる値を設定すると値を更新します()
    {
        tested.Age = 21;

        tested.Age.Should().Be(21);
    }

    /// <summary>値を更新したことを、呼び出し側が戻り値で判断できることを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 2: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と異なる値を設定するとtrueを返します()
    {
        var age = 20;

        tested.SetProperty(ref age, 21, delegate { }).Should().BeTrue();
    }

    /// <summary>値を更新しなかったことを、呼び出し側が戻り値で判断できることを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 3: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と等しい値を設定するとfalseを返します()
    {
        var age = 20;

        tested.SetProperty(ref age, 20, delegate { }).Should().BeFalse();
    }

    /// <summary>等しいかどうかを参照ではなく値で比べ、等しければフィールドを書き換えないことを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 4: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と等しい別のインスタンスを設定しても元のインスタンスを保ちます()
    {
        var 元の名前 = "太郎";
        var name = 元の名前;

        tested.SetProperty(ref name, new string(元の名前), delegate { });

        name.Should().BeSameAs(元の名前);
    }

    /// <summary>まだ値のないフィールドでも、現在の値との比較で例外にならずに値が入ることを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 5: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在の値がnullでもnullでない値を設定すると値を更新します()
    {
        string? name = null;

        tested.SetProperty(ref name, "花子", delegate { });

        name.Should().Be("花子");
    }

    /// <summary>プロパティ名を渡さない呼び出しでも、値を変えたプロパティの名前が購読者に届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 6: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void プロパティ名を省略して値を変えると呼び出し元のプロパティの変更を通知します()
    {
        tested.Age = 21;

        notified.Should().Equal("Age");
    }

    /// <summary>購読者が、受け取った送信元から値の変わったオブジェクトを特定できることを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 7: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 値を変えたオブジェクトを通知の送信元にします()
    {
        var senders = new List<object?>();
        tested.PropertyChanged += (sender, _) => senders.Add(sender);

        tested.Age = 21;

        senders.Should().ContainSingle().Which.Should().BeSameAs(tested);
    }

    /// <summary>通知を受け取る相手がいないオブジェクトでも、例外を出さずに値が変わることを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 8: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 購読者がいなくても値を更新します()
    {
        new Person { Age = 21 }.Age.Should().Be(21);
    }

    /// <summary>値が変わらない設定では、購読者に何も届かないことを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 9: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と等しい値を設定しても変更を通知しません()
    {
        tested.Age = tested.Age;

        notified.Should().BeEmpty();
    }

    /// <summary>通知の中でプロパティを読む購読者が、変更前の値を受け取らないことを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 10: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 変更の通知を受けた時点で更新後の値を取得できます()
    {
        var 通知時の年齢 = new List<int>();
        tested.PropertyChanged += (_, _) => 通知時の年齢.Add(tested.Age);

        tested.Age = 21;

        通知時の年齢.Should().Equal(21);
    }

    /// <summary>名前に連動する挨拶と氏名の変更が、名前自身の後に、名前のプロパティで指定した順で届くことを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 11: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 値を変えると自身に続けて連動するプロパティの変更を指定した順に通知します()
    {
        tested.FirstName = "花子";

        notified.Should().Equal("FirstName", "Greeting", "FullName");
    }

    /// <summary>連動の通知の中で氏名を読む購読者が、変更後の名前を含む氏名を受け取ることを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 12: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 連動するプロパティの通知を受けた時点で更新後の値を取得できます()
    {
        var 通知時の氏名 = new List<string>();
        tested.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == "FullName")
            {
                通知時の氏名.Add(tested.FullName);
            }
        };

        tested.FirstName = "花子";

        通知時の氏名.Should().Equal("山田 花子");
    }

    /// <summary>値が変わらない設定では、連動するプロパティの通知も購読者に届かないことを確かめます。</summary>
    [Fact(Skip = "変更通知・値の設定 13: このグループのRGRで、この番号のRedに着手するときに解除する")]
    public void 現在と等しい値を設定しても連動するプロパティの変更を通知しません()
    {
        tested.FirstName = tested.FirstName;

        notified.Should().BeEmpty();
    }

    /// <summary>値の設定に拡張メソッドを使う人物です。年齢には連動するプロパティがなく、名前には二つあります。</summary>
    sealed class Person : INotifyPropertyChanged
    {
        /// <summary>年齢または名前と、名前に連動するプロパティが変わったことを通知します。</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>年齢を取得または設定します。連動して変わるプロパティはありません。</summary>
        public int Age
        {
            get;
            set => this.SetProperty(ref field, value, PropertyChanged);
        } = 20;

        /// <summary>姓を除いた名前を取得または設定します。挨拶と氏名が、この順の指定で連動します。</summary>
        public string FirstName
        {
            get;
            set => this.SetProperty(ref field, value, PropertyChanged, [nameof(Greeting), nameof(FullName)]);
        } = "太郎";

        /// <summary>固定の姓と名前をつないだ氏名を取得します。</summary>
        public string FullName => $"山田 {FirstName}";

        /// <summary>名前を呼ぶ挨拶を取得します。</summary>
        public string Greeting => $"こんにちは、{FirstName}さん";
    }
}
