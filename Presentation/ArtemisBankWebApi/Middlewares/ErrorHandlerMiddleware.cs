using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentValidation;

namespace ArtemisBankWebApi.Middlewares
{
    public class ErrorHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlerMiddleware> _logger;

        public ErrorHandlerMiddleware(RequestDelegate next, ILogger<ErrorHandlerMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                // Deja que la petición siga su curso normal
                await _next(context);
            }
            catch (Exception error)
            {
                // Si explota en algún lado, cae aquí
                var response = context.Response;
                response.ContentType = "application/json";

                var problemDetails = new ProblemDetails
                {
                    Instance = context.Request.Path
                };

                switch (error)
                {
                    case ValidationException e:
                        // Si es un error de FluentValidation (Fase 3)
                        response.StatusCode = StatusCodes.Status400BadRequest;
                        problemDetails.Title = "Error de validación";
                        problemDetails.Status = StatusCodes.Status400BadRequest;
                        problemDetails.Detail = "Ocurrieron uno o más errores de validación de negocio.";
                        // Metemos la lista de errores dentro del estándar RFC 7807
                        problemDetails.Extensions["errors"] = e.Errors.Select(x => x.ErrorMessage).ToList();
                        break;

                    default:
                        // Errores graves (ej. BD caída, NullReference)
                        _logger.LogError(error, "Error interno no controlado: {Message}", error.Message);
                        response.StatusCode = StatusCodes.Status500InternalServerError;
                        problemDetails.Title = "Error interno del servidor";
                        problemDetails.Status = StatusCodes.Status500InternalServerError;
                        problemDetails.Detail = "Ocurrió un error inesperado procesando su solicitud.";
                        break;
                }

                var result = JsonSerializer.Serialize(problemDetails);
                await response.WriteAsync(result);
            }
        }
    }
}