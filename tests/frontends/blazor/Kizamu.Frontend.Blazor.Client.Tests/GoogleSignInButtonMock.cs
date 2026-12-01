using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

sealed class GoogleSignInButtonMock
{
    readonly Mock<IGoogleSignInButtonRenderer> renderer = new();
    Func<string, Task>? onCredential;

    public GoogleSignInButtonMock() =>
        renderer.Setup(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()))
            .Callback<ElementReference, Func<string, Task>>((_, callback) => onCredential = callback)
            .Returns(Task.CompletedTask);

    public IGoogleSignInButtonRenderer Object => renderer.Object;

    public Task NotifyCredentialAsync(string token)
    {
        onCredential.Should().NotBeNull();
        return onCredential(token);
    }

    public void ShouldHaveReceivedRenderRequest(Times times) =>
        renderer.Verify(it => it.RenderButtonAsync(It.IsAny<ElementReference>(), It.IsAny<Func<string, Task>>()), times);
}
