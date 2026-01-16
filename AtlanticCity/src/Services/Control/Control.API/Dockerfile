# Control API - Dockerfile
# Multi-stage build para optimizar tamaño de imagen

# ============================================================================
# STAGE 1: Build
# ============================================================================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copiar archivos de proyecto para restaurar dependencias (cache de capas)
COPY ["Services/Control/Control.Domain/Control.Domain.csproj", "Services/Control/Control.Domain/"]
COPY ["Services/Control/Control.Application/Control.Application.csproj", "Services/Control/Control.Application/"]
COPY ["Services/Control/Control.Infrastructure/Control.Infrastructure.csproj", "Services/Control/Control.Infrastructure/"]
COPY ["Services/Control/Control.API/Control.API.csproj", "Services/Control/Control.API/"]

RUN dotnet restore "Services/Control/Control.API/Control.API.csproj"

# Copiar todo el código fuente
COPY . .

# Compilar
WORKDIR "/src/Services/Control/Control.API"
RUN dotnet build "Control.API.csproj" -c Release -o /app/build

# ============================================================================
# STAGE 2: Publish
# ============================================================================
FROM build AS publish
RUN dotnet publish "Control.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ============================================================================
# STAGE 3: Runtime
# ============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Usuario no-root para seguridad
RUN adduser --disabled-password --gecos '' appuser
USER appuser

COPY --from=publish /app/publish .

# Variables de entorno
ENV ASPNETCORE_URLS=http://+:80
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 80

ENTRYPOINT ["dotnet", "Control.API.dll"]
