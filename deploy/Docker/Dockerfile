FROM mcr.microsoft.com/dotnet/sdk:9.0 AS sdk

FROM sdk AS restore
WORKDIR /src
COPY ["src/Orders.Api/Orders.Api.csproj", "src/Orders.Api/"]
RUN dotnet restore "src/Orders.Api/Orders.Api.csproj"

FROM restore AS build
COPY . .
WORKDIR /src/src/Orders.Api
RUN dotnet build "Orders.Api.csproj" --configuration Release --no-restore

FROM build AS publish
RUN dotnet publish "Orders.Api.csproj" --configuration Release --output /app/publish --no-build

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Orders.Api.dll"]
