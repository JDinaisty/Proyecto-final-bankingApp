using Asp.Versioning;
using Core.Application.Features.Users.Commands.CreateCommerceUser;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.ToggleUserStatus;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Users.Queries.GetAllUsers;
using Core.Application.Features.Users.Queries.GetCommerceUsers;
using Core.Application.Features.Users.Queries.GetUserById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace ArtemisBank.WebApi.Controllers.v1
{
    [ApiController]
    [Route("api/v{version:apiVersion}/users")]
    [Authorize(AuthenticationSchemes = "Bearer", Roles = "Administrador")]
    [ApiVersion("1.0")]
    public class UsersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public UsersController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllUsersQuery query)
        {
            var users = await _mediator.Send(query);
            return Ok(users);
        }

        [HttpGet("commerce")]
        public async Task<IActionResult> GetCommerceUsers([FromQuery] GetCommerceUsersQuery query)
        {
            var users = await _mediator.Send(query);
            return Ok(users);
        }

        [HttpGet("{id}", Name = "GetUserById")]
        public async Task<IActionResult> GetById(string id)
        {
            var user = await _mediator.Send(new GetUserByIdQuery { Id = id });
            if (user == null || user.Data == null) return NotFound();
            return Ok(user);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateUserCommand command)
        {
            var response = await _mediator.Send(command);
            if (response.HasError)
                return Conflict(new { Message = response.Error });

            return CreatedAtRoute("GetUserById", new { version = "1.0", id = response.Data.Id }, response.Data);
        }

        [HttpPost("commerce/{commerceId}")]
        public async Task<IActionResult> CreateCommerceUser(string commerceId, [FromBody] CreateCommerceUserCommand command)
        {
            command.CommerceId = commerceId;
            var response = await _mediator.Send(command);

            if (response.HasError)
            {
                if (response.Error.Contains("no existe")) return NotFound(new { Message = response.Error });
                return Conflict(new { Message = response.Error });
            }

            return CreatedAtRoute("GetUserById", new { version = "1.0", id = response.Data.Id }, response.Data);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateUserCommand command)
        {
            command.Id = id;
            var response = await _mediator.Send(command);
            if (response.HasError) return Conflict(new { Message = response.Error });

            return NoContent();
        }

        [HttpPatch("{id}/status")]
        public async Task<IActionResult> ToggleStatus(string id, [FromBody] ToggleUserStatusCommand command)
        {
            command.Id = id;
            var response = await _mediator.Send(command);
            if (response.HasError) return BadRequest(new { Message = response.Error });

            return NoContent();
        }
    }
}