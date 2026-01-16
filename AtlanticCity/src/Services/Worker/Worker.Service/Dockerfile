# Worker Service - Dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copiar archivos de proyecto
COPY ["Services/Control/Control.Domain/Control.Domain.csproj", "Services/Control/Control.Domain/"]
COPY ["Services/Control/Control.Application/Control.Application.csproj", "Services/Control/Control.Application/"]
COPY ["Services/Control/Control.Infrastructure/Control.Infrastructure.csproj", "Services/Control/Control.Infrastructure/"]
COPY ["Services/Worker/Worker.Application/Worker.Application.csproj", "Services/Worker/Worker.Application/"]
COPY ["Services/Worker/Worker.Service/Worker.Service.csproj", "Services/Worker/Worker.Service/"]

RUN dotnet restore "Services/Worker/Worker.Service/Worker.Service.csproj"

COPY . .

WORKDIR "/src/Services/Worker/Worker.Service"
RUN dotnet build "Worker.Service.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Worker.Service.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

RUN adduser --disabled-password --gecos '' appuser
USER appuser

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "Worker.Service.dll"]
