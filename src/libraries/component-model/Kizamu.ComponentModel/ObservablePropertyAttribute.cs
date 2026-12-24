namespace Kizamu.ComponentModel;

/// <summary>値が変わったことを通知するプロパティの本体を、付けたpartialプロパティに生成するよう指定します。</summary>
/// <remarks>
/// プロパティを宣言する型もpartialにします。契約上は、その型に <see cref="System.ComponentModel.INotifyPropertyChanged"/> の実装も生成します。
/// 現在は生成器が未実装のため、付けても何も生成しません。
/// </remarks>
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class ObservablePropertyAttribute : Attribute;
