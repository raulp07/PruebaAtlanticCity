// ============================================================================
// Program.cs - Punto de entrada del Worker Service
// Configuración y arranque del background service
// ============================================================================

using Control.Application.Interfaces;
using Control.Domain.Interfaces;
using Control.Infrastructure.Messaging;
using Control.Infrastructure.Persistence;
using Control.Infrastructure.Repositories;
using Control.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Worker.Application.Interfaces;
using Worker.Application.Services;
using Worker.Service;

var builder = Host.CreateApplicationBuilder(args);

// ============================================================================
// CONFIGURACIÓN DE SERVICIOS
// ============================================================================

// Base de datos - PostgreSQL
builder.Services.AddDbContext<ControlDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions
            .EnableRetryOnFailure(3)
            .CommandTimeout(60)));

// Configuración de opciones
builder.Services.Configure<SeaweedFSOptions>(
    builder.Configuration.GetSection(SeaweedFSOptions.SectionName));
builder.Services.Configure<RabbitMQOptions>(
    builder.Configuration.GetSection(RabbitMQOptions.SectionName));
builder.Services.Configure<RabbitMQWorkerOptions>(
    builder.Configuration.GetSection(RabbitMQWorkerOptions.SectionName));

// HttpClient para SeaweedFS
builder.Services.AddHttpClient<IFileStorageService, SeaweedFSStorageService>();

// Repositorios
builder.Services.AddScoped<IBulkUploadRepository, BulkUploadRepository>();
builder.Services.AddScoped<IUploadedRecordRepository, UploadedRecordRepository>();

// RabbitMQ EventBus
builder.Services.AddSingleton<IEventBus, RabbitMQEventBus>();

// Servicio de procesamiento
builder.Services.AddScoped<IBulkUploadProcessingService, BulkUploadProcessingService>();

// Worker service
builder.Services.AddHostedService<BulkUploadWorker>();

// Logging
builder.Logging.AddConsole();

var host = builder.Build();

// Aplicar migraciones al iniciar
using (var scope = host.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ControlDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

await host.RunAsync();
