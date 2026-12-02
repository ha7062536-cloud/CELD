
# =========================
# BUILD STAGE
# =========================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

WORKDIR /app

# Install Node.js 20
RUN apt-get update \
    && apt-get install -y curl \
    && curl -fsSL https://deb.nodesource.com/setup_20.x | bash - \
    && apt-get install -y nodejs \
    && rm -rf /var/lib/apt/lists/*

# Copy project files
COPY . .

# Install React dependencies
RUN npm ci

# Publish ASP.NET Core
# The CELD.csproj target builds the React frontend
RUN dotnet publish CELD.csproj -c Release -o /app/publish

# =========================
# RUNTIME STAGE
# =========================
FROM mcr.microsoft.com/dotnet/aspnet:9.0

WORKDIR /app

# Copy published .NET application
COPY --from=build /app/publish .

# Copy React frontend to the directory expected by Program.cs
COPY --from=build /app/src/server/wwwroot ./src/server/wwwroot

# Render configuration
ENV ASPNETCORE_URLS=http://0.0.0.0:10000

EXPOSE 10000

ENTRYPOINT ["dotnet", "CELD.dll"]
