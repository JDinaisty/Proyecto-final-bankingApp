using Asp.Versioning;
using Core.Application.Features.Commerces.Commands.CreateCommerce;
using Core.Application.Features.Commerces.Commands.ToggleCommerceStatus;
using Core.Application.Features.Commerces.Commands.UpdateCommerce;
using Core.Application.Features.Commerces.Queries.GetAllCommerces;
using Core.Application.Features.Commerces.Queries.GetCommerceById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace ArtemisBank.WebApi.Controllers.v1
{
    [ApiController]
    [Route("api/v{version:apiVersion}/commerce")]
    [Authorize(Roles = "Administrador")] // Seguridad requerida
    [ApiVersion("1.0")]
    public class CommerceController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CommerceController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllCommercesQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}", Name = "GetCommerceById")]
        public async Task<IActionResult> GetById(string id)
        {
            var result = await _mediator.Send(new GetCommerceByIdQuery { Id = id });
            if (result.HasError) return NotFound(new { Message = result.Error });
            return Ok(result.Data);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCommerceCommand command)
        {
            var response = await _mediator.Send(command);
            if (response.HasError) return Conflict(new { Message = response.Error });

            // Usamos CreatedAtRoute para apuntar correctamente al endpoint versionado
            return CreatedAtRoute("GetCommerceById", new { version = "1.0", id = response.Data.Id }, response.Data);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateCommerceCommand command)
        {
            command.Id = id;
            var response = await _mediator.Send(command);

            if (response.HasError)
            {
                if (response.Error.Contains("no existe")) return NotFound(new { Message = response.Error });
                return Conflict(new { Message = response.Error });
            }

            return NoContent();
        }

        [HttpPatch("{id}/status")]
        public async Task<IActionResult> ToggleStatus(string id, [FromBody] ToggleCommerceStatusCommand command)
        {
            command.Id = id;
            var response = await _mediator.Send(command);
            if (response.HasError) return BadRequest(new { Message = response.Error });

            return NoContent();
        }
    }
}