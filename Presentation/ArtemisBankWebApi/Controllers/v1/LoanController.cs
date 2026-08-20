using ArtemisBankLogic.DTOs.Loan;
using ArtemisBankLogic.Features.Loans.Commands;
using ArtemisBankLogic.Features.Loans.Queries;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ArtemisBankWebApi.Controllers.v1
{
    [ApiController]
    [Route("api/v{version:apiVersion}/loan")]
    [ApiVersion("1.0")]
    [Authorize(Roles = "Administrador")]
    public class LoanController : ControllerBase
    {
        private readonly IMediator _mediator;

        public LoanController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // POST: /api/v1/loan
        [HttpPost]
        public async Task<IActionResult> CreateLoan([FromBody] LoanWriteDto request)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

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
                if (result.IsHighRiskConflict)
                {
                    return Conflict(result.RiskData);
                }

                return Problem(
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Error de validación"
                );
            }

            return Created(string.Empty, result.LoanData);
        }

        // GET: /api/v1/loan
        [HttpGet]
        public async Task<IActionResult> GetLoans([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string status = "Activo", [FromQuery] string? identification = null)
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

        // GET: /api/v1/loan/{id}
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

        // PATCH: /api/v1/loan/{id}/rate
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