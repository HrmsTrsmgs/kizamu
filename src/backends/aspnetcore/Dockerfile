FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props dotnet-tools.json ./
COPY contracts/ contracts/
COPY scripts/Generate-ApiContracts.ps1 scripts/Generate-ApiContracts.ps1
COPY src/ src/
RUN dotnet tool restore
RUN dotnet publish src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Kizamu.Backend.AspNetCore.Api.dll"]
