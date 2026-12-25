namespace Kizamu.ComponentModel;

/// <summary><see cref="ObservablePropertyAttribute"/> を付けたプロパティの値が変わったとき、連動して変わる別のプロパティの変更も通知するよう指定します。</summary>
/// <param name="propertyName">連動して変更を通知するプロパティの名前。</param>
/// <remarks>
/// 連動するプロパティが複数ある場合は、その数だけ付けます。契約上は、付けたプロパティ自身の後に、付けた順で通知します。
/// 生成器は <see cref="ObservablePropertyAttribute"/> を付けたプロパティの設定時に、この属性で指定した名前を通知の対象として渡します。
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true, Inherited = false)]
public sealed class NotifyPropertyChangedForAttribute(string propertyName) : Attribute
{
    /// <summary>連動して変更を通知するプロパティの名前を取得します。</summary>
    public string PropertyName { get; } = propertyName;
}
