using Microsoft.AspNetCore.Mvc;
using MediatR;
using Core.Application.DTOs.SavingsAccounts;
using ArtemisBankLogic.Features.SavingsAccounts.Commands;
using ArtemisBankLogic.Features.SavingsAccounts.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http; // Agregado para los StatusCodes
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApi.Controllers
{
    [ApiController]
    [Route("api/savings-account")]
    [Authorize(Roles = "Administrador")] // Seguridad requerida por el documento
    public class SavingsAccountController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SavingsAccountController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // GET: /api/savings-account
        [HttpGet]
        public async Task<IActionResult> GetAccounts([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string status = "activa", [FromQuery] string type = "todas", [FromQuery] string? identification = null)
        {
            var query = new GetAllSavingsAccountsQuery
            {
                Page = page,
                PageSize = pageSize,
                Status = status,
                Type = type,
                Identification = identification
            };

            var result = await _mediator.Send(query);

            if (result.HasError)
            {
                return Problem(
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Parámetros inválidos"
                );
            }

            return Ok(result.Data);
        }

        // POST: /api/savings-account
        [HttpPost]
        public async Task<IActionResult> CreateAccount([FromBody] SavingsAccountWriteDto request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState); // Estándar RFC 7807 para modelos

            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            var command = new CreateSecondaryAccountCommand
            {
                ClientId = request.ClientId,
                InitialBalance = request.InitialBalance,
                AdminUserId = adminId
            };

            var result = await _mediator.Send(command);

            if (result.HasError)
            {
                if (result.Error == "NOT_FOUND")
                {
                    return Problem(
                        detail: "El cliente indicado no existe.",
                        statusCode: StatusCodes.Status404NotFound,
                        title: "No encontrado"
                    );
                }

                return Problem(
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Error de validación"
                );
            }

            return Created(string.Empty, result.Data); // Retorna 201 Created
        }

        // GET: /api/savings-account/{accountNumber}/transactions
        [HttpGet("{accountNumber}/transactions")]
        public async Task<IActionResult> GetTransactions(string accountNumber, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var query = new GetAccountTransactionsQuery
            {
                AccountNumber = accountNumber,
                Page = page,
                PageSize = pageSize
            };

            var result = await _mediator.Send(query);

            if (result.HasError)
            {
                if (result.Error == "NOT_FOUND")
                {
                    return Problem(
                        detail: "La cuenta indicada no existe.",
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

        // PATCH: /api/savings-account/{accountNumber}/cancel
        [HttpPatch("{accountNumber}/cancel")]
        public async Task<IActionResult> CancelAccount(string accountNumber)
        {
            var command = new CancelSecondaryAccountCommand
            {
                AccountNumber = accountNumber
            };

            var result = await _mediator.Send(command);

            if (result.HasError)
            {
                if (result.Error == "NOT_FOUND")
                {
                    return Problem(
                        detail: "La cuenta indicada no existe.",
                        statusCode: StatusCodes.Status404NotFound,
                        title: "No encontrado"
                    );
                }

                return Problem(
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Error al cancelar cuenta"
                );
            }

            return NoContent(); // Devuelve 204 No Content cuando es exitoso
        }
    }
}