# Build stage
FROM mcr.microsoft.com/dotnet/core/sdk:3.1 AS build
WORKDIR /src

COPY TaskManager.Domain/TaskManager.Domain.csproj TaskManager.Domain/
COPY TaskManager.Application/TaskManager.Application.csproj TaskManager.Application/
COPY TaskManager.Infrastructure/TaskManager.Infrastructure.csproj TaskManager.Infrastructure/
COPY TaskManager.API/TaskManager.API.csproj TaskManager.API/

RUN dotnet restore TaskManager.API/TaskManager.API.csproj

COPY . .

RUN dotnet publish TaskManager.API/TaskManager.API.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/core/sdk:3.1 AS migrator
WORKDIR /src

COPY TaskManager.Domain/TaskManager.Domain.csproj TaskManager.Domain/
COPY TaskManager.Application/TaskManager.Application.csproj TaskManager.Application/
COPY TaskManager.Infrastructure/TaskManager.Infrastructure.csproj TaskManager.Infrastructure/
COPY TaskManager.API/TaskManager.API.csproj TaskManager.API/

RUN dotnet restore TaskManager.API/TaskManager.API.csproj

COPY . .

RUN dotnet build TaskManager.API/TaskManager.API.csproj -c Release --no-restore \
    && dotnet tool install --global dotnet-ef --version 3.1.32

ENV PATH="$PATH:/root/.dotnet/tools"

ENTRYPOINT ["dotnet", "ef", "database", "update", \
    "--project", "TaskManager.Infrastructure", \
    "--startup-project", "TaskManager.API", \
    "--configuration", "Release", \
    "--no-build"]

# Runtime stage
FROM mcr.microsoft.com/dotnet/core/aspnet:3.1 AS runtime
WORKDIR /app

RUN mkdir -p logs && chmod 755 logs

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "TaskManager.API.dll"]
