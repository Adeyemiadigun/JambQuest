FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/JamQuest.slnx ./src/
COPY src/JamQuest.Domain/JamQuest.Domain.csproj ./src/JamQuest.Domain/
COPY src/JamQuest.Application/JamQuest.Application.csproj ./src/JamQuest.Application/
COPY src/JamQuest.Infrastructure/JamQuest.Infrastructure.csproj ./src/JamQuest.Infrastructure/
COPY src/JamQuest.API/JamQuest.API.csproj ./src/JamQuest.API/

RUN dotnet restore src/JamQuest.API/JamQuest.API.csproj

COPY src/ ./src/
RUN dotnet publish src/JamQuest.API/JamQuest.API.csproj \
    --configuration Release \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0-alpine AS final
WORKDIR /app

RUN adduser -D appuser
COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER appuser

ENTRYPOINT ["dotnet", "JamQuest.API.dll"]
