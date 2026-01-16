// ============================================================================
// Program.cs - API Gateway con YARP
// Punto de entrada único para todos los microservicios
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

// Configurar YARP Reverse Proxy
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://frontend:3000")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseCors("AllowFrontend");

app.MapReverseProxy();
app.MapHealthChecks("/health");

// Endpoint raíz
app.MapGet("/", () => Results.Ok(new 
{ 
    service = "Atlantic City API Gateway",
    version = "1.0.0",
    status = "running",
    endpoints = new
    {
        auth = "/api/auth",
        bulkUpload = "/api/bulkupload",
        notification = "/api/notification"
    }
}));

app.Run();
