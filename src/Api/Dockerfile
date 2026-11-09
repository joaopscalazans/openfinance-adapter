FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/Api/Api.csproj", "src/Api/"]
COPY ["src/Application/Application.csproj", "src/Application/"]
COPY ["src/Domain/Domain.csproj", "src/Domain/"]
COPY ["src/Infrastructure/Infrastructure.csproj", "src/Infrastructure/"]
RUN dotnet restore "src/Api/Api.csproj"

COPY . .

FROM build AS dev
WORKDIR /src/src/Api
ENV ASPNETCORE_ENVIRONMENT=Development                                                                                                                 
ENV DOTNET_USE_POLLING_FILE_WATCHER=true                                                                                                               
ENTRYPOINT ["dotnet", "watch", "run", "--no-launch-profile"]     

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
WORKDIR /src/src/Api
RUN dotnet publish ".Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
