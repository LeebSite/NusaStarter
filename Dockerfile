# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props global.json ./
COPY src/NusaStarter.Domain/NusaStarter.Domain.csproj src/NusaStarter.Domain/
COPY src/NusaStarter.Application/NusaStarter.Application.csproj src/NusaStarter.Application/
COPY src/NusaStarter.Infrastructure/NusaStarter.Infrastructure.csproj src/NusaStarter.Infrastructure/
COPY src/NusaStarter.Api/NusaStarter.Api.csproj src/NusaStarter.Api/
RUN dotnet restore src/NusaStarter.Api/NusaStarter.Api.csproj
COPY . .
WORKDIR /src/src/NusaStarter.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build --chown=app:app /app/publish .
USER app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "NusaStarter.Api.dll"]
