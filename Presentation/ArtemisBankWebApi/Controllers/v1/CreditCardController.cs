using Asp.Versioning;
using Core.Application.Features.CreditCards.Commands.CancelCreditCard;
using Core.Application.Features.CreditCards.Commands.CreateCreditCard;
using Core.Application.Features.CreditCards.Commands.UpdateCreditCardLimit;
using Core.Application.Features.CreditCards.Queries.GetAllCreditCards;
using Core.Application.Features.CreditCards.Queries.GetCreditCardDetails;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace ArtemisBank.WebApi.Controllers.v1
{
    [ApiController]
    [Route("api/credit-card")]
    [Authorize(Roles = "Administrador")] // Seguridad requerida
    [ApiVersion("1.0")]
    public class CreditCardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CreditCardController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllCreditCardsQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDetails(Guid id)
        {
            var result = await _mediator.Send(new GetCreditCardDetailsQuery { Id = id });
            if (result.HasError) return NotFound(new { Message = result.Error });
            return Ok(result.Data);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCreditCardCommand command)
        {
            var response = await _mediator.Send(command);
            if (response.HasError) return BadRequest(new { Message = response.Error });

            return CreatedAtAction(nameof(GetDetails), new { id = response }, response.Data);
        }

        [HttpPatch("{id}/limit")]
        public async Task<IActionResult> UpdateLimit(Guid id, [FromBody] UpdateCreditCardLimitCommand command)
        {
            command.Id = id;
            var response = await _mediator.Send(command);
            if (response.HasError) return BadRequest(new { Message = response.Error });

            return NoContent();
        }

        [HttpPatch("{id}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var response = await _mediator.Send(new CancelCreditCardCommand { Id = id });
            if (response.HasError) return BadRequest(new { Message = response.Error });

            return NoContent();
        }
    }
}