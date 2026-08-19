using Microsoft.AspNetCore.Mvc;
using MediatR;
using ArtemisBankLogic.Features.HermesPay.Commands;
using ArtemisBankLogic.Features.HermesPay.Queries;
using Core.Application.DTOs.HermesPay;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http; // Agregado para los StatusCodes
using System.Security.Claims;
using System.Threading.Tasks;
using System;

namespace ArtemisBankWebApi.Controllers
{
    [ApiController]
    [Route("pay")]
    [Authorize(Roles = "Administrador,Comercio")] // Seguridad requerida habilitada
    public class HermesPayController : ControllerBase
    {
        private readonly IMediator _mediator;

        public HermesPayController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // GET: /pay/get-transactions/{commerceId}
        [HttpGet("get-transactions/{commerceId}")]
        public async Task<IActionResult> GetTransactions(Guid commerceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var command = new GetCommerceTransactionsQuery
            {
                UrlCommerceId = commerceId,
                UserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
                TokenCommerceId = GetCommerceIdFromToken(),
                Page = page,
                PageSize = pageSize
            };

            var result = await _mediator.Send(command);

            if (result.HasError)
            {
                if (result.Error == "FORBIDDEN")
                {
                    return Problem(
                        detail: "Acceso denegado. No tiene permisos para consultar este comercio.",
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Acceso denegado"
                    );
                }

                if (result.Error == "NOT_FOUND")
                {
                    return Problem(
                        detail: "El comercio indicado no existe.",
                        statusCode: StatusCodes.Status404NotFound,
                        title: "No encontrado"
                    );
                }

                return Problem(
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Error en la solicitud"
                );
            }

            return Ok(result.Data);
        }

        // POST: /pay/process-payment/{commerceId}
        [HttpPost("process-payment/{commerceId}")]
        public async Task<IActionResult> ProcessPayment(Guid commerceId, [FromBody] PaymentProcessWriteDto request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState); // Estándar RFC 7807 nativo para modelos

            var command = new ProcessPaymentCommand
            {
                UrlCommerceId = commerceId,
                UserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
                TokenCommerceId = GetCommerceIdFromToken(),
                CardNumber = request.CardNumber,
                MonthExpirationCard = request.MonthExpirationCard,
                YearExpirationCard = request.YearExpirationCard,
                Cvc = request.Cvc,
                TransactionAmount = request.TransactionAmount
            };

            var result = await _mediator.Send(command);

            if (result.HasError)
            {
                if (result.Error == "FORBIDDEN")
                {
                    return Problem(
                        detail: "Acceso denegado. No tiene permisos para utilizar este recurso.",
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Acceso denegado"
                    );
                }

                if (result.Error == "NOT_FOUND")
                {
                    return Problem(
                        detail: "El comercio indicado no existe.",
                        statusCode: StatusCodes.Status404NotFound,
                        title: "No encontrado"
                    );
                }

                return Problem(
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Error al procesar pago"
                );
            }

            return NoContent(); // 204 No Content (El pago fue procesado correctamente)
        }

        // Método privado para extraer el CommerceId del JWT si existe
        private Guid? GetCommerceIdFromToken()
        {
            var commerceIdClaim = User.FindFirstValue("CommerceId");
            if (Guid.TryParse(commerceIdClaim, out Guid parsedId))
            {
                return parsedId;
            }
            return null; // Retorna null si el token no tiene el claim de CommerceId
        }
    }
}