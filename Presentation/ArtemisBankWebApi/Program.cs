using Application;
using Asp.Versioning;
using Core.Application.Mappings;
using Core.Infrastructure.Data;
using Domain.ValueObjects;
using Infrastructure.Identity;
using Infrastructure.Shared;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// 1. REGISTRAR API VERSIONING (ESTO SOLUCIONA EL ERROR)
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0); // Versión por defecto (1.0)
    options.AssumeDefaultVersionWhenUnspecified = true; // Si no se especifica, asume la por defecto
    options.ReportApiVersions = true; // Agrega las versiones soportadas en los Headers de la respuesta
})
.AddApiExplorer(options =>
{
    // Configuración para que Swagger entienda las versiones (v1, v2, etc.)
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

// 2. Registrar configuración JWT y Swagger (Extensiones)
//builder.Services.AddJwtAuthentication(builder.Configuration);
//builder.Services.AddSwaggerExtension();

// 3. REGISTRAR EL DB CONTEXTO 
builder.Services.AddDbContext<AppDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 4. CONFIGURAR MAIL SETTINGS
builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));

// 5. REGISTRAR TODAS LAS CAPAS DE LA ARQUITECTURA ONION
builder.Services.AddApplicationLayer();
builder.Services.AddIdentityLayerIocForWenApp(builder.Configuration);
builder.Services.AddPersistenceLayerIocForWebApp(builder.Configuration);
builder.Services.AddSharedLayerIoc(builder.Configuration);

// 6. REGISTRAR AUTOMAPPER
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(UserProfile).Assembly);
    cfg.AddMaps(typeof(Infrastructure.Identity.Mappings.IdentityProfile).Assembly);
});

builder.Services.AddHealthChecks();

var app = builder.Build();

// Ejecutar seeders si es necesario
await app.Services.RunIdentitySeedAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Habilitar Swagger UI en entorno de desarrollo
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Real Estate API v1");
    });
}

app.UseHttpsRedirection();

// IMPORTANTE: El orden de estos middlewares es estricto
app.UseAuthentication();
app.UseAuthorization();

app.UseHealthChecks("/health");
app.MapControllers();

app.Run();