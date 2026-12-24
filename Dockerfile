
# ============================================================
# Stage 1: Build and Publish
# ============================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

# Copy source code and project files
COPY . .

# Restore API dependencies
RUN dotnet restore "PurchaseManagement.API/PurchaseManagement.API.csproj"

# Publish API
RUN dotnet publish "PurchaseManagement.API/PurchaseManagement.API.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish


# ============================================================
# Stage 2: Runtime
# ============================================================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

WORKDIR /app

# Copy published application
COPY --from=build /app/publish .

# Create writable directory for Serilog file logs
RUN mkdir -p /app/logs \
    && chown -R $APP_UID:$APP_UID /app

# Configure HTTP endpoint
ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

# Run as non-root user
USER $APP_UID

ENTRYPOINT ["dotnet", "PurchaseManagement.API.dll"]
