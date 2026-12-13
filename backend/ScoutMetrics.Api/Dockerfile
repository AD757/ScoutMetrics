# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore ScoutMetrics.Api.csproj
RUN dotnet publish ScoutMetrics.Api.csproj -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN groupadd --system --gid 1001 appgroup && useradd --system --uid 1001 --gid appgroup appuser
USER appuser
EXPOSE 8080
ENTRYPOINT ["dotnet", "ScoutMetrics.Api.dll"]
