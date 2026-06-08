# gRPC API Dockerfile
# Multi-stage build for .NET 10.0 WebSocket Chat API with MySQL

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .

RUN dotnet restore
RUN dotnet publish "g.csproj" -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Install netcat for health checks and entrypoint script
RUN apt-get update && apt-get install -y netcat-traditional && rm -rf /var/lib/apt/lists/*

# Copy published app from build stage
COPY --from=build /app/publish .

# Copy entrypoint script
COPY entrypoint.sh /app/entrypoint.sh
RUN chmod +x /app/entrypoint.sh

# Set environment variables
ENV ASPNETCORE_URLS=https://+:5068
ENV ASPNETCORE_ENVIRONMENT=Development
ENV DOTNET_RUNNING_IN_CONTAINER=true
ENV WEBSOCKET_DB_HOST=mysql
ENV WEBSOCKET_DB_PORT=3306

# Generate self-signed certificate for HTTPS (development only)
RUN apt-get update && apt-get install -y openssl && rm -rf /var/lib/apt/lists/* && \
    openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
    -keyout /app/cert.key -out /app/cert.crt \
    -subj "/C=DK/ST=State/L=City/O=Org/CN=localhost" && \
    openssl pkcs12 -export -in /app/cert.crt -inkey /app/cert.key \
    -out /app/cert.pfx -passout pass:password

#To trust the certificate (Windows and macOS only) run:
CMD ["dotnet", "dev-certs", "https", "--trust"]

# Expose port
EXPOSE 5068

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 \
  CMD curl -f --insecure https://localhost:5068/api/csrf-token || exit 1

# Start the application with entrypoint script
ENTRYPOINT ["dotnet", "WebSocketApi.dll"]
