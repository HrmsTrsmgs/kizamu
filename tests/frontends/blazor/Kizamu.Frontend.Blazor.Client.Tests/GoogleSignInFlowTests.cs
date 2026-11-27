using AwesomeAssertions;
using Bunit;
using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Frontend.Blazor.Client.Tests;

using static TimeRecords.TimeRecordGatewayMocks;

public sealed class GoogleSignInFlowTests : IDisposable
{
    readonly BunitContext context = new();
    readonly GoogleSignInButtonMock google = new();
    readonly Mock<HttpMessageHandler> handler = HttpMessageHandlerMocks.Create();
    readonly HttpClient client;

    public GoogleSignInFlowTests()
    {
        handler.RespondWithJson<TimeRecordResponse[]>([]);
        client = new(handler.Object) { BaseAddress = new("http://localhost/") };
        context.Services.AddSingleton(client);
        context.Services.AddSingleton(google.Object);
        context.Services.AddSingleton(new HealthStatusViewModel(HealthGatewayMocks.CreateWithResponse(Task.FromResult(true))));
        context.Services.AddTimeRecordGatewayFactory();
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public async Task Googleの認証コールバックで受け取ったIDトークンを記録サービスの生成処理に渡します()
    {
        string? 記録通信に渡されたトークン = null;
        context.Services.AddSingleton<Func<string, ITimeRecordGateway>>(
            token =>
            {
                記録通信に渡されたトークン = token;
                return 一覧を返す記録サービスを用意する([]).Object;
            });
        var tested = context.Render<Client.App>();

        await tested.InvokeAsync(() => google.NotifyCredential("google-id-token"));

        記録通信に渡されたトークン.Should().Be("google-id-token");
    }

    [Fact]
    public async Task Google認証後の初回一覧取得では受け取ったIDトークンをBearer認証で送ります()
    {
        var tested = context.Render<Client.App>();

        await tested.InvokeAsync(() => google.NotifyCredential("google-id-token"));

        tested.WaitForAssertion(() =>
        {
            handler.VerifyRequest(HttpMethod.Get, "/api/time-records", "Bearer google-id-token", Times.Once());
        });
    }

    public void Dispose()
    {
        context.Dispose();
        client.Dispose();
    }
}
