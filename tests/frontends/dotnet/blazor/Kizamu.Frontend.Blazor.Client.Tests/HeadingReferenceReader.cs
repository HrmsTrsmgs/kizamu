using Bunit;
using Microsoft.AspNetCore.Components;

namespace Kizamu.Frontend.Blazor.Client.Tests;

/// <summary>画面部品ごとの見出しIDとアクセシビリティー参照を読み取ります。</summary>
static class HeadingReferenceReader
{
    /// <summary>各部品内の見出しIDと、その部品が参照する見出しIDを表示順に返します。</summary>
    /// <param name="tested">見出しとアクセシビリティー参照を読み取る描画済みコンポーネント。</param>
    /// <param name="selector">比較対象となる領域を表示順に抽出する CSS セレクター。</param>
    /// <returns>各領域の h2 見出しの ID と aria-labelledby 属性を同じ表示順で格納した二つの配列。見出し要素がない領域では前者の対応位置が null、aria-labelledby 属性がない領域では後者の対応位置が null です。</returns>
    public static (string?[] HeadingIds, string?[] References) Read(IRenderedComponent<IComponent> tested, string selector)
    {
        var regions = tested.FindAll(selector);
        var headingIds =
            from region in regions
            select region.QuerySelector("h2")?.Id;
        var references =
            from region in regions
            select region.GetAttribute("aria-labelledby");

        return ([.. headingIds], [.. references]);
    }
}
