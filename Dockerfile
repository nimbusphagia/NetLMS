FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/NetLMS.Domain/NetLMS.Domain.csproj src/NetLMS.Domain/
COPY src/NetLMS.Application/NetLMS.Application.csproj src/NetLMS.Application/
COPY src/NetLMS.Infrastructure/NetLMS.Infrastructure.csproj src/NetLMS.Infrastructure/
COPY src/NetLMS.Api/NetLMS.Api.csproj src/NetLMS.Api/
RUN dotnet restore src/NetLMS.Api/NetLMS.Api.csproj

COPY src src
RUN dotnet publish src/NetLMS.Api/NetLMS.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
USER $APP_UID

COPY --from=build /app .

EXPOSE 8080
ENTRYPOINT ["dotnet", "NetLMS.Api.dll"]
