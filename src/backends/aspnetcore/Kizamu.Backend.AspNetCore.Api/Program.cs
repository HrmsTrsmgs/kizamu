using Kizamu.Backend.AspNetCore.Infrastructure.Authentication;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Health;
using Kizamu.Backend.AspNetCore.Api.Endpoints.TimeRecords;
using Kizamu.Backend.AspNetCore.Api.Endpoints.Projects;

var app = CreateApplication(args);
app.Run();

static WebApplication CreateApplication(string[] args)
{
    var builder = WebApplication.CreateBuilder(args);
    var connectionString = builder.Configuration.GetConnectionString("Kizamu");
    AddTimeRecordServices(builder.Services, connectionString);
    AddProjectServices(builder.Services, connectionString);
    builder.Services.AddSingleton<HttpClient>(_ => new());
    builder.Services.AddSingleton(
        services => new GoogleIdTokenVerifier(
            builder.Configuration["GOOGLE_CLIENT_ID"] ?? "",
            services.GetRequiredService<HttpClient>()));

    var app = builder.Build();
    app.MapHealthEndpoint();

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

static void AddProjectServices(IServiceCollection services, string? connectionString)
{
    if (connectionString is null)
    {
        services.AddSingleton<IUserProjectRepositoryProvider, InMemoryUserProjectRepositoryProvider>();
        services.AddSingleton<ProjectOperationsFactory>();
        services.AddSingleton<AuthenticatedProjectOperationsProvider>();
        return;
    }

    services.AddScoped(_ => new DatabaseProjectRepository(connectionString));
    services.AddScoped<IUserProjectRepositoryProvider, DatabaseUserProjectRepositoryProvider>();
    services.AddScoped<ProjectOperationsFactory>();
    services.AddScoped<AuthenticatedProjectOperationsProvider>();
}

static void AddTimeRecordServices(IServiceCollection services, string? connectionString)
{
    services.AddSingleton<TimeProvider>(TimeProvider.System);
    if (connectionString is null)
    {
        services.AddSingleton<IUserTimeRecordRepositoryProvider, InMemoryUserTimeRecordRepositoryProvider>();
        services.AddSingleton<TimeRecordOperationsFactory>();
        services.AddSingleton<AuthenticatedTimeRecordOperationsProvider>();
        return;
    }

    var updateLock = new Lock();
    services.AddScoped(_ => new DatabaseTimeRecordRepository(connectionString, updateLock));
    services.AddScoped<IUserTimeRecordRepositoryProvider, DatabaseUserTimeRecordRepositoryProvider>();
    services.AddScoped<TimeRecordOperationsFactory>();
    services.AddScoped<AuthenticatedTimeRecordOperationsProvider>();
}

static async ValueTask<object?> RequireSameOrigin(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
{
    if (context.HttpContext.Request.Headers["Sec-Fetch-Site"] != "same-origin")
        return Results.StatusCode(StatusCodes.Status403Forbidden);

    return await next(context);
}
