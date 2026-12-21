FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props dotnet-tools.json ./
COPY contracts/ contracts/
COPY scripts/Generate-ApiContracts.ps1 scripts/Generate-ApiContracts.ps1
COPY src/frontends/dotnet/blazor/ src/frontends/dotnet/blazor/
COPY src/domains/dotnet/Kizamu.Domain/ src/domains/dotnet/Kizamu.Domain/
COPY src/libraries/web-ui/ src/libraries/web-ui/
COPY src/libraries/data-exchange/ src/libraries/data-exchange/
COPY src/api/dotnet/Kizamu.Api.Contracts/Kizamu.Api.Contracts.csproj src/api/dotnet/Kizamu.Api.Contracts/
RUN dotnet tool restore
ARG GOOGLE_CLIENT_ID
ARG ENVIRONMENT_NOTICE_JSON
RUN { \
    printf '{"Google":{"ClientId":"%s"}' "$GOOGLE_CLIENT_ID"; \
    if [ -n "$ENVIRONMENT_NOTICE_JSON" ]; then \
        printf ',"EnvironmentNotice":%s' "$ENVIRONMENT_NOTICE_JSON"; \
    fi; \
    printf '}\n'; \
} > src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Client/wwwroot/appsettings.json
RUN dotnet publish src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Server -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Kizamu.Frontend.Blazor.Server.dll"]
