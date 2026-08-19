using ArtemisBankLogic.DTOs.Loan;
using ArtemisBankLogic.Features.Loans.Commands;
using ArtemisBankLogic.Features.Loans.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http; // Agregado para los StatusCodes
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace ArtemisBankWebApi.Controllers
{
    [ApiController]
    [Route("api/loan")]
    [Authorize(Roles = "Administrador")] // Solo el Administrador puede consumir esto
    public class LoanController : ControllerBase
    {
        private readonly IMediator _mediator;

        public LoanController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // POST: /api/loan
        [HttpPost]
        public async Task<IActionResult> CreateLoan([FromBody] LoanWriteDto request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState); // Estándar RFC 7807 nativo para modelos

            // Se extrae el ID del Administrador logueado en el JWT
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            var command = new CreateLoanCommand
            {
                ClientId = request.ClientId,
                CapitalAmount = request.CapitalAmount,
                TermInMonths = request.TermInMonths,
                AnnualInterestRate = request.AnnualInterestRate,
                ConfirmHighRisk = request.ConfirmHighRisk,
                AdminUserId = adminId
            };

            var result = await _mediator.Send(command);

            if (result.HasError)
            {
                // Si la lógica detectó Alto Riesgo y no se confirmó, se envía un 409 Conflict
                if (result.IsHighRiskConflict)
                {
                    // Como el documento pide una estructura específica con riskType y deudas,
                    // lo devolvemos como Conflict, pero el Global Exception Handler o el [ApiController]
                    // lo formatean si es necesario. (Dejamos la data estructurada de riesgo).
                    return Conflict(result.RiskData);
                }

                return Problem(
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Error de validación"
                );
            }

            // Se retorna código 201 con los datos del préstamo
            return Created(string.Empty, result.LoanData);
        }

        // GET: /api/loan
        [HttpGet]
        public async Task<IActionResult> GetLoans([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string status = "activos", [FromQuery] string? identification = null)
        {
            var query = new GetAllLoansQuery
            {
                Page = page,
                PageSize = pageSize,
                Status = status,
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

        // GET: /api/loan/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetLoanById(string id)
        {
            var query = new GetLoanByIdQuery { Id = id };
            var result = await _mediator.Send(query);

            if (result.HasError)
            {
                if (result.Error == "NOT_FOUND")
                {
                    return Problem(
                        detail: "El préstamo indicado no existe.",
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

        // PATCH: /api/loan/{id}/rate
        [HttpPatch("{id}/rate")]
        public async Task<IActionResult> UpdateLoanRate(string id, [FromBody] LoanUpdateRateWriteDto request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var command = new UpdateLoanRateCommand
            {
                Id = id,
                AnnualInterestRate = request.AnnualInterestRate
            };

            var result = await _mediator.Send(command);

            if (result.HasError)
            {
                if (result.Error == "NOT_FOUND")
                {
                    return Problem(
                        detail: "El préstamo indicado no existe.",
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

            return NoContent();
        }
    }
}