using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Health;
using Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Users;

var app = CreateApplication(args);
app.Run();

// 起動引数からホストを構成し、利用者ごとの操作サービスとHTTP APIを登録したアプリケーションを返します。
static WebApplication CreateApplication(string[] args)
{
    var builder = WebApplication.CreateBuilder(args);
    AddTimeRecordServices(builder.Services);
    AddProjectServices(builder.Services);
    builder.Services.AddSingleton<HttpClient>(_ => new());
    builder.Services.AddSingleton(
        services => new GoogleIdTokenVerifier(
            builder.Configuration["GOOGLE_CLIENT_ID"] ?? "",
            services.GetRequiredService<HttpClient>()));

    var app = builder.Build();
    app.MapHealthEndpoint();

    app.MapGroup("/api/me").AddEndpointFilter(RequireSameOrigin).MapGetMeEndpoint();

    var projectEndpoints = app.MapGroup("/api/projects").AddEndpointFilter(RequireSameOrigin);
    projectEndpoints.MapRegisterProjectEndpoint();
    projectEndpoints.MapGetProjectsEndpoint();

    var timeRecordEndpoints = app.MapGroup("/api/time-records");
    var sameOriginEndpoints = timeRecordEndpoints.MapGroup("").AddEndpointFilter(RequireSameOrigin);
    sameOriginEndpoints.MapStartTimeRecordEndpoint();
    sameOriginEndpoints.MapEndTimeRecordEndpoint();

    timeRecordEndpoints.MapGetTimeRecordsEndpoint();

    return app;
}

// ホストのサービスコレクションに利用者ごとのプロジェクト保存先と操作サービスを登録します。
static void AddProjectServices(IServiceCollection services)
{
    services.AddSingleton<IUserProjectRepositoryProvider, InMemoryUserProjectRepositoryProvider>();
    services.AddSingleton<ProjectOperationsFactory>();
    services.AddSingleton<AuthenticatedProjectOperationsProvider>();
}

// ホストのサービスコレクションに記録時刻の取得元、利用者ごとの記録保存先と操作サービスを登録します。
static void AddTimeRecordServices(IServiceCollection services)
{
    services.AddSingleton<TimeProvider>(TimeProvider.System);
    services.AddSingleton<IUserTimeRecordRepositoryProvider, InMemoryUserTimeRecordRepositoryProvider>();
    services.AddSingleton<TimeRecordOperationsFactory>();
    services.AddSingleton<AuthenticatedTimeRecordOperationsProvider>();
}

// 現在の要求が同一オリジンからのものなら後続処理の応答を返し、条件を満たさない要求は拒否します。
static async ValueTask<object?> RequireSameOrigin(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
{
    if (context.HttpContext.Request.Headers["Sec-Fetch-Site"] != "same-origin")
        return Results.StatusCode(StatusCodes.Status403Forbidden);

    return await next(context);
}
