using Bunit;
using Kizamu.Frontend.Blazor.Client.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests.Authentication;

public sealed class AuthenticationControlsTests
{
    [Fact]
    public void 未認証の表示を繰り返し描画してもGoogleボタンは一度だけ初期化します()
    {
        using var context = new BunitContext();
        var google = new Mock<IGoogleSignInButtonRenderer>();
        context.Services.AddSingleton(google.Object);
        var tested = context.Render<AuthenticationControls>(parameters => parameters.Add(it => it.OnCredential, _ => { }));

        tested.Render();

        google.Verify(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()), Times.Once());
    }
}
