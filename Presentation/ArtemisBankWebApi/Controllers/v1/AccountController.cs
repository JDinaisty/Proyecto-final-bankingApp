using ArtemisBankLogic.DTOs.Api;
using Asp.Versioning;
using Core.Application.Features.Account.Commands.Authenticate;
using Core.Application.Features.Account.Commands.ConfirmAccount;
using Core.Application.Features.Account.Commands.ForgotPassword;
using Core.Application.Features.Account.Commands.ResetPassword;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtemisBank.WebApi.Controllers.v1
{
    [ApiController]
    [Route("api/v{version:apiVersion}/account")]
    [ApiVersion("1.0")]
    public class AccountController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AccountController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> AuthenticateAsync([FromBody] AuthenticationRequest request)
        {
            var command = new AuthenticateCommand { UserName = request.UserName, Password = request.Password };
            var response = await _mediator.Send(command);

            if (response.HasError)
                return Unauthorized(new { Message = response.Error });

            return Ok(response.Data);
        }

        [HttpPost("confirm")]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmAccountAsync([FromBody] ConfirmAccountRequest request)
        {
            // Solo le pasamos el token crudo
            var command = new ConfirmAccountCommand { userName = request.userName, Token = request.Token };
            var response = await _mediator.Send(command);

            if (response.HasError)
                return BadRequest(new { Message = response.Error });

            return NoContent();
        }

        [HttpPost("get-reset-token")]
        [AllowAnonymous]
        public async Task<IActionResult> GetResetTokenAsync([FromBody] ForgotPasswordRequest request)
        {
            var command = new ForgotPasswordCommand
            {
                UserName = request.UserName,
                // Le pasamos "api" para que el servicio envíe el correo en formato Token y no Link
                Origin = "api"
            };
            var response = await _mediator.Send(command);

            if (response.HasError)
                return BadRequest(new { Message = response.Error });

            return NoContent();
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordRequest request)
        {
            var command = new ResetPasswordCommand
            {
                UserName = request.UserName, // Puede ser el UserName según actualizamos en CredentialRecoveryService
                Token = request.Token,
                Password = request.Password,
                ConfirmPassword = request.ConfirmPassword
            };
            var response = await _mediator.Send(command);

            if (response.HasError)
                return BadRequest(new { Message = response.Error });

            return NoContent();
        }
    }
}