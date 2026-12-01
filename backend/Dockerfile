# Multi-stage build for MrMind / IdeaHub ASP.NET Core 8 API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore dependencies using csproj layer caching
COPY src/IdeaHub.Domain/IdeaHub.Domain.csproj src/IdeaHub.Domain/
COPY src/IdeaHub.Application/IdeaHub.Application.csproj src/IdeaHub.Application/
COPY src/IdeaHub.Infrastructure/IdeaHub.Infrastructure.csproj src/IdeaHub.Infrastructure/
COPY src/IdeaHub.Api/IdeaHub.Api.csproj src/IdeaHub.Api/
RUN dotnet restore src/IdeaHub.Api/IdeaHub.Api.csproj

# Copy source and publish Release build
COPY src/ src/
RUN dotnet publish src/IdeaHub.Api/IdeaHub.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Non-root user provided by official .NET 8 runtime image
USER $APP_UID

# Render injects $PORT dynamically; default to 8080 for local Docker / Fly.io
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet IdeaHub.Api.dll"]
