using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

sealed class GoogleSignInButtonMock
{
    readonly Mock<IGoogleSignInButtonRenderer> renderer = new();
    Action<string>? onCredential;

    public GoogleSignInButtonMock() =>
        renderer.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Action<string>>()))
            .Callback<ElementReference, Action<string>>((_, callback) => onCredential = callback)
            .Returns(Task.CompletedTask);

    public IGoogleSignInButtonRenderer Object => renderer.Object;

    public void NotifyCredential(string token)
    {
        onCredential.Should().NotBeNull();
        onCredential(token);
    }

    public void VerifyRendered(Times times) =>
        renderer.Verify(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Action<string>>()), times);
}
