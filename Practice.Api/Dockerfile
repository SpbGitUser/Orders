FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Practice.Api/Practice.Api.csproj Practice.Api/
COPY Practice.Data/Practice.Data.csproj Practice.Data/
COPY Practice.Migrations/Practice.Migrations.csproj Practice.Migrations/
RUN dotnet restore Practice.Api/Practice.Api.csproj

COPY . .
RUN dotnet publish Practice.Api/Practice.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
COPY --from=build /app/publish .
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
    CMD curl -fsS http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "Practice.Api.dll"]
