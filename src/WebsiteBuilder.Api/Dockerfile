# ==============================================================================
# Multi-stage Dockerfile for WebsiteBuilder.Api (.NET 8)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and csproj files first for optimal layer caching
COPY WebsiteBuilder.sln ./
COPY src/WebsiteBuilder.Domain/WebsiteBuilder.Domain.csproj src/WebsiteBuilder.Domain/
COPY src/WebsiteBuilder.Application/WebsiteBuilder.Application.csproj src/WebsiteBuilder.Application/
COPY src/WebsiteBuilder.Infrastructure/WebsiteBuilder.Infrastructure.csproj src/WebsiteBuilder.Infrastructure/
COPY src/WebsiteBuilder.Api/WebsiteBuilder.Api.csproj src/WebsiteBuilder.Api/
COPY tests/WebsiteBuilder.Domain.UnitTests/WebsiteBuilder.Domain.UnitTests.csproj tests/WebsiteBuilder.Domain.UnitTests/
COPY tests/WebsiteBuilder.Application.UnitTests/WebsiteBuilder.Application.UnitTests.csproj tests/WebsiteBuilder.Application.UnitTests/

RUN dotnet restore src/WebsiteBuilder.Api/WebsiteBuilder.Api.csproj

COPY src/ src/
RUN dotnet publish src/WebsiteBuilder.Api/WebsiteBuilder.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install curl for container healthcheck
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV KestrelPorts__Http=8080 \
    KestrelPorts__Grpc=8081 \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080 8081

HEALTHCHECK --interval=15s --timeout=5s --start-period=25s --retries=5 \
    CMD curl -fsS http://localhost:8080/health || exit 1

USER app
ENTRYPOINT ["dotnet", "WebsiteBuilder.Api.dll"]
