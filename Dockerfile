# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY FollowUpService.Api/FollowUpService.Api.csproj FollowUpService.Api/
RUN dotnet restore FollowUpService.Api/FollowUpService.Api.csproj

COPY FollowUpService.Api/ FollowUpService.Api/
WORKDIR /src/FollowUpService.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "FollowUpService.Api.dll"]
