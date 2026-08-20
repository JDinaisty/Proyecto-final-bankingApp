using Application;
using Core.Application.Mappings;
using Core.Infrastructure.Data;
using Domain.ValueObjects;
using Infrastructure.Identity;
using Infrastructure.Shared;
using Microsoft.EntityFrameworkCore;
using Serilog;

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Lee toda la configuración de Serilog directamente desde el appsettings.json
    Log.Logger = new LoggerConfiguration()
        .ReadFrom.Configuration(builder.Configuration)
        .CreateLogger();

    builder.Host.UseSerilog();

    Log.Information("Iniciando la aplicación web Artemis Banking Pro...");

    // Habilitar el acceso al HttpContext desde los servicios
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddControllers();
    builder.Services.AddControllersWithViews();

    builder.Services.AddSession(opt =>
    {
        opt.IdleTimeout = TimeSpan.FromMinutes(15);
        opt.Cookie.HttpOnly = true;
    });

    builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));

    builder.Services.AddApplicationLayer();
    builder.Services.AddIdentityLayerIocForWenApp(builder.Configuration);

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

    builder.Services.AddPersistenceLayerIocForWebApp(builder.Configuration);
    builder.Services.AddSharedLayerIoc(builder.Configuration);

    builder.Services.AddAutoMapper(cfg =>
    {
        cfg.AddMaps(typeof(UserProfile).Assembly);
        cfg.AddMaps(typeof(Infrastructure.Identity.Mappings.IdentityProfile).Assembly);
    });

    builder.Services.AddDbContext<AppDBContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

    var app = builder.Build();

    // Middleware para loguear las peticiones HTTP automáticamente (irá a la carpeta de requests)
    app.UseSerilogRequestLogging();

    // Seeds
    await app.Services.RunIdentitySeedAsync();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseAuthentication();
    app.UseSession();
    app.UseAuthorization();

    app.UseStaticFiles();
    app.MapStaticAssets();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Account}/{action=Login}/{id?}")
        .WithStaticAssets();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "La aplicación falló al arrancar de forma crítica.");
}
finally
{
    Log.CloseAndFlush();
}