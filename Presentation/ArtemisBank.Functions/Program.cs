using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Infrastructure.Identity; // Tu namespace donde está AddPersistenceLayerIocForWebApp
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.Services.Admin;

var builder = FunctionsApplication.CreateBuilder(args);

// Configuramos la aplicación (Esto arregla la advertencia AZFW001)
builder.ConfigureFunctionsWebApplication();

// Agregamos tus capas de base de datos
builder.Services.AddPersistenceLayerIocForWebApp(builder.Configuration);

// Registramos el LoanService que usará la función
builder.Services.AddScoped<ILoanService, LoanService>();

builder.Build().Run();