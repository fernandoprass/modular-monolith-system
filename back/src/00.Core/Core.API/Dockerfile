FROM mcr.microsoft.com/dotnet/sdk:11.0.101@sha256:2a660309f71c98a08ed4f643fa97af262918c1ceb692121c05b08ad9b5e36e01 AS build
WORKDIR /src

COPY global.json ./
COPY back/Directory.Packages.props back/
COPY back/src/ back/src/
RUN dotnet restore -p:EnforceApplicationLocks=true "back/src/00.Core/Core.API/Core.API.csproj"
RUN dotnet publish "back/src/00.Core/Core.API/Core.API.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false \
    /p:BuildInParallel=false \
    /m:1

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16@sha256:48d998547a4ababd526e52f9d11420393ca8671648025978813ec7f46feae8b4 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Core.API.dll"]
