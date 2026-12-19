using System.Globalization;

namespace Kizamu.Frontend.Blazor.Client.TimeRecords;

/// <summary>作業記録の時刻をHTMLのdatetime属性に格納する表記を定めます。</summary>
static class HtmlDateTimeExtensions
{
    /// <summary>日時のオフセットとミリ秒を保持したまま、HTMLの機械可読な属性値を得る拡張を提供します。</summary>
    /// <param name="self">HTMLでの表示および機械可読な属性値の元になる日時。</param>
    extension(DateTimeOffset self)
    {
        /// <summary>元のUTCオフセットを保ち、小数秒をミリ秒まで含む日時文字列を返します。4桁目以降は切り捨てます。</summary>
        /// <returns>HTML の time 要素の datetime 属性に使う、オフセット付きの日時文字列。</returns>
        public string ToHtmlDateTimeAttribute() =>
            self.ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);
    }
}
