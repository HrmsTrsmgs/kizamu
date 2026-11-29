using Bunit;
using Microsoft.AspNetCore.Components;

namespace Kizamu.Frontend.Blazor.Client.Tests;

/// <summary>画面部品ごとの見出しIDとアクセシビリティー参照を読み取ります。</summary>
static class HeadingReferenceReader
{
    /// <summary>各部品内の見出しIDと、その部品が参照する見出しIDを表示順に返します。</summary>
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
