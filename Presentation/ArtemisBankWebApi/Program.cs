using Application;
using ArtemisBankWebApi.Middlewares;
using Asp.Versioning;
using Core.Infrastructure.Data;
using Domain.ValueObjects;
using Infrastructure.Identity;
using Infrastructure.Shared;
using Microsoft.EntityFrameworkCore;
using RealEstateApi.Extensions;
using Serilog;

// 1. INICIALIZAR SERILOG ANTES DE QUE ARRANQUE LA APP
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("Logs/ArtemisBankLog-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Iniciando la Web API de Artemis Bank Pro...");
    var builder = WebApplication.CreateBuilder(args);

    // 2. USAR SERILOG COMO EL LOGGER OFICIAL DE LA APLICACIÓN
    builder.Host.UseSerilog();

    // Add services to the container.
    builder.Services.AddControllers();

    // 3. AGREGAR SOPORTE PARA PROBLEM DETAILS (Estándar RFC 7807)
    builder.Services.AddProblemDetails();

    // 4. REGISTRAR API VERSIONING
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

    builder.Services.AddEndpointsApiExplorer();

    // 5. Registrar configuración JWT y Swagger (MANTENIDO ACTIVO)
    builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddSwaggerExtension();

    // 6. REGISTRAR EL DB CONTEXTO 
    builder.Services.AddDbContext<AppDBContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

    // 7. CONFIGURAR MAIL SETTINGS
    builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));

    // 8. REGISTRAR TODAS LAS CAPAS DE LA ARQUITECTURA ONION
    builder.Services.AddApplicationLayer();
    builder.Services.AddIdentityLayerIocForWenApp(builder.Configuration);
    builder.Services.AddPersistenceLayerIocForWebApp(builder.Configuration);
    builder.Services.AddSharedLayerIoc(builder.Configuration);

    // 8.1 REGISTRAR MEDIATR PARA CQRS (Usamos una clase fuertemente tipada)
    builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Core.Application.Mappings.CreditCardProfile).Assembly));

    // 9. REGISTRAR AUTOMAPPER
    builder.Services.AddAutoMapper(cfg =>
    {
        cfg.AddMaps(typeof(Core.Application.Mappings.CreditCardProfile).Assembly);
        cfg.AddMaps(typeof(Infrastructure.Identity.Mappings.IdentityProfile).Assembly);
    });

    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // 10. HABILITAR EL GLOBAL EXCEPTION HANDLER CUSTOMIZADO
    app.UseMiddleware<ErrorHandlerMiddleware>(); // <-- Simplificado usando la importación

    // Ejecutar seeders DE FORMA SEGURA
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            await services.RunIdentitySeedAsync();
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "Ocurrió un error crítico al intentar ejecutar los Seeds de Identity.");
        }
    }

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Artemis Banking Pro API v1");
        });
    }

    app.UseHttpsRedirection();

    // IMPORTANTE: El orden de estos middlewares es estricto
    app.UseAuthentication();
    app.UseAuthorization();

    // 11. REGISTRAR MIDDLEWARE DE SERILOG PARA AUDITORÍA DE PETICIONES HTTP
    app.UseSerilogRequestLogging();

    app.UseHealthChecks("/health");
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "La aplicación falló al arrancar.");
}
finally
{
    Log.CloseAndFlush(); // Cierra el archivo de log correctamente al apagar
}