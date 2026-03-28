FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5341

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Install Node.js for frontend build
RUN apt-get update && apt-get install -y curl && \
    curl -fsSL https://deb.nodesource.com/setup_20.x | bash - && \
    apt-get install -y nodejs && \
    rm -rf /var/lib/apt/lists/*

# Copy project files and restore
COPY src/LogFlow.Server/LogFlow.Server.csproj LogFlow.Server/
COPY src/LogFlow.Client/LogFlow.Client.csproj LogFlow.Client/
RUN dotnet restore "LogFlow.Server/LogFlow.Server.csproj"

# Build frontend
COPY src/LogFlow.Web/ LogFlow.Web/
WORKDIR /src/LogFlow.Web
RUN npm ci && npm run build

# Build server
WORKDIR /src
COPY src/ .
RUN dotnet publish "LogFlow.Server/LogFlow.Server.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LogFlow.Server.dll"]
