# Multi-stage build: the SDK image compiles the app, the smaller ASP.NET image runs it
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["ChampHeart.MVC/ChampHeart.MVC.csproj", "ChampHeart.MVC/"]
RUN dotnet restore "ChampHeart.MVC/ChampHeart.MVC.csproj"
COPY . .
WORKDIR "/src/ChampHeart.MVC"
RUN dotnet build "ChampHeart.MVC.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ChampHeart.MVC.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ChampHeart.MVC.dll"]
