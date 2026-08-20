using ArtemisBankLogic.Features.HermesPay.Commands;
using ArtemisBankLogic.Features.HermesPay.Queries;
using Asp.Versioning;
using Core.Application.DTOs.HermesPay;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApi.Controllers.v1
{
    [ApiController]
    [Route("api/v{version:apiVersion}/pay")]
    [ApiVersion("1.0")]
    [Authorize(Roles = "Administrador,Comercio")]
    public class HermesPayController : ControllerBase
    {
        private readonly IMediator _mediator;

        public HermesPayController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // GET: /api/v1/pay/get-transactions/{commerceId}
        [HttpGet("get-transactions/{commerceId}")]
        public async Task<IActionResult> GetTransactions(Guid commerceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var command = new GetCommerceTransactionsQuery
            {
                UrlCommerceId = commerceId,
                UserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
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

        // POST: /api/v1/pay/process-payment/{commerceId}
        [HttpPost("process-payment/{commerceId}")]
        public async Task<IActionResult> ProcessPayment(Guid commerceId, [FromBody] PaymentProcessWriteDto request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var command = new ProcessPaymentCommand
            {
                UrlCommerceId = commerceId,
                UserRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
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

            return NoContent();
        }
    }
}