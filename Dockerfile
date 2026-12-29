
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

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

# Build and publish the application
RUN dotnet publish CELD.csproj -c Release -o /app/publish

# Verify that React generated index.html
RUN test -f /app/src/server/wwwroot/index.html

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

# Copy .NET application
COPY --from=build /app/publish .

# Copy React frontend to standard ASP.NET wwwroot
COPY --from=build /app/src/server/wwwroot ./wwwroot

# Verify frontend exists in final image
RUN test -f /app/wwwroot/index.html

ENV ASPNETCORE_URLS=http://0.0.0.0:10000

EXPOSE 10000

ENTRYPOINT ["dotnet", "CELD.dll"]


