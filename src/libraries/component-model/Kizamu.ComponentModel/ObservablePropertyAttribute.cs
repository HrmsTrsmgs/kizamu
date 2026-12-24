namespace Kizamu.ComponentModel;

/// <summary>値が変わったことを通知するプロパティの本体を、付けたpartialプロパティに生成するよう指定します。</summary>
/// <remarks>
/// プロパティを宣言する型はpartialのclassにします。recordには対応せず、付けるとコンパイルエラーになります。契約上は、その型に <see cref="System.ComponentModel.INotifyPropertyChanged"/> の実装も生成します。
/// 現在の生成器は、<see cref="System.ComponentModel.INotifyPropertyChanged"/> の実装と、値を保持して値が変わると変更を通知する本体を生成します。
/// </remarks>
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class ObservablePropertyAttribute : Attribute;
