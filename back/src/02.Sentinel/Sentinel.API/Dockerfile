FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src

COPY global.json ./
COPY back/Directory.Packages.props back/
COPY back/src/ back/src/
RUN dotnet restore -p:EnforceApplicationLocks=true "back/src/02.Sentinel/Sentinel.API/Sentinel.API.csproj"
RUN dotnet publish "back/src/02.Sentinel/Sentinel.API/Sentinel.API.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Sentinel.API.dll"]
