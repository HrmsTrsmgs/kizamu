FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/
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
