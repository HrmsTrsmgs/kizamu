using Kizamu.Frontend.Blazor.Client;
using Kizamu.Frontend.Blazor.Infrastructure.Health;
using Kizamu.Frontend.Blazor.Presentation.Health;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IHealthGateway, HealthApiClient>();
builder.Services.AddTransient<HealthStatusViewModel>();
builder.Services.AddTimeRecordGatewayFactory();
builder.Services.AddProjectGatewayFactory();
builder.Services.AddScoped<IGoogleSignInButtonRenderer, GoogleSignInButtonRenderer>();
builder.Services.AddSingleton(TimeProvider.System);
await builder.Build().RunAsync();
