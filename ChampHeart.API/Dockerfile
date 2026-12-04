# Multi-stage build: the SDK image compiles the app, the smaller ASP.NET image runs it
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["ChampHeart.API/ChampHeart.API.csproj", "ChampHeart.API/"]
RUN dotnet restore "ChampHeart.API/ChampHeart.API.csproj"
COPY . .
WORKDIR "/src/ChampHeart.API"
RUN dotnet build "ChampHeart.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ChampHeart.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ChampHeart.API.dll"]
