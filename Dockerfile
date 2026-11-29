FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/JamQuest.slnx ./src/
COPY src/JamQuest.Domain/JamQuest.Domain.csproj ./src/JamQuest.Domain/
COPY src/JamQuest.Application/JamQuest.Application.csproj ./src/JamQuest.Application/
COPY src/JamQuest.Infrastructure/JamQuest.Infrastructure.csproj ./src/JamQuest.Infrastructure/
COPY src/JamQuest.API/JamQuest.API.csproj ./src/JamQuest.API/

RUN dotnet restore src/JamQuest.API/JamQuest.API.csproj

COPY src/JamQuest.Domain/ ./src/JamQuest.Domain/
COPY src/JamQuest.Application/ ./src/JamQuest.Application/
COPY src/JamQuest.Infrastructure/ ./src/JamQuest.Infrastructure/
COPY src/JamQuest.API/ ./src/JamQuest.API/

RUN dotnet publish src/JamQuest.API/JamQuest.API.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0-alpine AS final
WORKDIR /app

RUN apk add --no-cache wget && adduser -D appuser
COPY --from=build --chown=appuser:appuser /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER appuser

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://127.0.0.1:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "JamQuest.API.dll"]
