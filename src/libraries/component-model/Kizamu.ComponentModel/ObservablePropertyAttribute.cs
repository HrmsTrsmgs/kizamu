namespace Kizamu.ComponentModel;

/// <summary>値が変わったことを通知するプロパティの本体を、付けたpartialプロパティに生成するよう指定します。</summary>
/// <remarks>
/// プロパティを宣言する型もpartialにします。契約上は、その型に <see cref="System.ComponentModel.INotifyPropertyChanged"/> の実装も生成します。
/// 現在の生成器は、<see cref="System.ComponentModel.INotifyPropertyChanged"/> の実装と、まだ動作しない仮の本体を生成します。本体は値を保持せず、変更も通知しません。
/// </remarks>
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class ObservablePropertyAttribute : Attribute;
