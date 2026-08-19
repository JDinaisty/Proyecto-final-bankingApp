using Application;
using Asp.Versioning;
using Core.Application.Mappings;
using Core.Infrastructure.Data;
using Domain.ValueObjects;
using Infrastructure.Identity;
using Infrastructure.Shared;
using Microsoft.EntityFrameworkCore;
using ArtemisBankWebApi.Extensions;
using Microsoft.Extensions.Logging;
using Serilog; // <-- AGREGADO PARA SERILOG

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

    // 1. REGISTRAR API VERSIONING
    builder.Services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

    builder.Services.AddEndpointsApiExplorer();

    // 2. Registrar configuración JWT y Swagger (Extensiones)
    //builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddSwaggerExtension();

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

    // 4. HABILITAR EL GLOBAL EXCEPTION HANDLER CUSTOMIZADO
    app.UseMiddleware<ArtemisBankWebApi.Middlewares.ErrorHandlerMiddleware>();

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

    app.UseAuthentication();
    app.UseAuthorization();

    // 5. REGISTRAR MIDDLEWARE DE SERILOG PARA AUDITORÍA DE PETICIONES HTTP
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