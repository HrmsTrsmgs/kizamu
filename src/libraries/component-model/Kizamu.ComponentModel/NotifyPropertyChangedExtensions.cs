using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Kizamu.ComponentModel;

/// <summary>変更を通知する型のプロパティで、値の更新と通知をまとめて行う拡張メソッドを提供します。</summary>
public static class NotifyPropertyChangedExtensions
{
    /// <summary>変更を通知する型が、自身のプロパティに値を設定するための拡張です。</summary>
    /// <param name="self">プロパティを持ち、通知の送信元になるオブジェクト。</param>
    extension(INotifyPropertyChanged self)
    {
        /// <summary>現在と異なる値であれば更新し、変更したプロパティと連動するプロパティの変更を通知します。</summary>
        /// <typeparam name="T">プロパティの値の型。</typeparam>
        /// <param name="field">現在の値を保持し、更新の対象となるフィールド。</param>
        /// <param name="value">設定する値。<see cref="object.Equals(object, object)"/> で現在の値と等しければ、更新も通知もしません。</param>
        /// <param name="handler">通知を受け取る購読者。<see langword="null"/> の場合は通知せずに値を更新します。</param>
        /// <param name="linkedProperties">連動して変更を通知するプロパティの名前。変更したプロパティの後に、指定した順で通知します。</param>
        /// <param name="propertyName">変更したプロパティの名前。省略すると、呼び出し元のプロパティの名前を使います。</param>
        /// <returns>値を更新した場合は <see langword="true"/>、現在の値と等しい場合は <see langword="false"/>。</returns>
        /// <remarks>値を更新してから通知するため、購読者は更新後の値を取得できます。</remarks>
        public bool SetProperty<T>(
            ref T field,
            T value,
            PropertyChangedEventHandler? handler,
            ReadOnlySpan<string> linkedProperties = default,
            [CallerMemberName] string propertyName = "")
        {
            if (Equals(field, value)) return false;

            field = value;
            ReadOnlySpan<string> changedProperties = [propertyName, .. linkedProperties];
            foreach (var changedProperty in changedProperties)
                handler?.Invoke(self, new(changedProperty));
            return true;
        }
    }
}
