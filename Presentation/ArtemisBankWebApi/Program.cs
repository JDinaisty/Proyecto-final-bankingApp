using Application;
using Asp.Versioning;
using Core.Application.Mappings;
using Core.Infrastructure.Data;
using Domain.ValueObjects;
using Infrastructure.Identity;
using Infrastructure.Shared;
using Microsoft.EntityFrameworkCore;
using RealEstateApi.Extensions;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddProblemDetails();

// 1. REGISTRAR API VERSIONING
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0); // Versión por defecto (1.0)
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

// 2. Registrar configuración JWT y Swagger (DESCOMENTADO Y ARREGLADO)
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddSwaggerExtension();

// 3. REGISTRAR EL DB CONTEXTO 
builder.Services.AddDbContext<AppDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 4. CONFIGURAR MAIL SETTINGS
builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));

// 5. REGISTRAR TODAS LAS CAPAS DE LA ARQUITECTURA ONION
// IMPORTANTE: Asegúrate de que AddApplicationLayer registre MediatR, si no, lo registramos aquí abajo.
builder.Services.AddApplicationLayer();
builder.Services.AddIdentityLayerIocForWenApp(builder.Configuration);
builder.Services.AddPersistenceLayerIocForWebApp(builder.Configuration);
builder.Services.AddSharedLayerIoc(builder.Configuration);

// 5.1 REGISTRAR MEDIATR PARA CQRS (Usamos una clase fuertemente tipada para evitar FileNotFoundException)
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Core.Application.Mappings.CreditCardProfile).Assembly));

// 6. REGISTRAR AUTOMAPPER
builder.Services.AddAutoMapper(cfg =>
{
    // Usamos la referencia segura al Assembly de la capa de aplicación
    cfg.AddMaps(typeof(Core.Application.Mappings.CreditCardProfile).Assembly);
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

    // Habilitar Swagger UI
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Artemis Bank API v1");
    });
}

app.UseHttpsRedirection();

// IMPORTANTE: El orden de estos middlewares es estricto
app.UseAuthentication();
app.UseAuthorization();
app.UseHealthChecks("/health");

app.MapControllers();

app.Run();