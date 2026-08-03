using Application.DTOs;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identiti;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace Identity.Services
{
    /// <summary>
    /// Servicio responsable de gestionar las transiciones de estado de la cuenta (Activación, Inactivación, Confirmación).
    /// </summary>
    public class UserStatusService : IUserStatusService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public UserStatusService(UserManager<ApplicationUser> userManager, IEmailService emailService)
        {
            _userManager = userManager;
            _emailService = emailService;
        }

        public async Task<ResponseDto> ConfrimAccountAsync(string userId, string token)
        {
            ResponseDto responseDto = new() { HasError = false };

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                responseDto.Error = "Error al autenticar, usuario ya autenticado o inexistente";
                responseDto.HasError = true;
                return responseDto;
            }

            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (result.Succeeded)
            {
                user.IsActiveAccount = true;
                result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    responseDto.Error = $"Error al activar la cuenta";
                    responseDto.HasError = true;
                    return responseDto;
                }

                responseDto.Error = $"Cuenta confirmada: Bienvenido {user.UserName}";
                responseDto.HasError = false;
                return responseDto;
            }
            else
            {
                responseDto.Error = "Ocurrió un error al confirmar";
                responseDto.HasError = true;
                return responseDto;
            }
        }

        public async Task<ResponseDto> DesactivateAsync(Guid id)
        {
            ResponseDto responseDto = new() { HasError = false };
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Esta cuenta no está registrada";
                return responseDto;
            }

            user.IsActiveAccount = false;
            await _userManager.UpdateAsync(user);
            return responseDto;
        }

        public async Task<ResponseDto> ActivateAsync(Guid id)
        {
            ResponseDto responseDto = new() { HasError = false };
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Esta cuenta no está registrada";
                return responseDto;
            }

            user.IsActiveAccount = true;
            await _userManager.UpdateAsync(user);
            return responseDto;
        }

        public async Task ResendActivationEmailAsync(string userName, string origin)
        {
            ApplicationUser user = await _userManager.FindByNameAsync(userName);

            // Regla de Seguridad contra enumeración de usuarios
            if (user == null || user.EmailConfirmed)
            {
                return;
            }

            string verificationUri = await GetVerificationEmailUriAsync(user, origin);

            var emailRequest = new EmailRequestDto()
            {
                To = user.Email,
                Subject = "Email verification",
                HtmlBody = _emailService.HtmlBodyCreateDefault(user.UserName, verificationUri)
            };

            await _emailService.SendAsync(emailRequest);
        }

        #region Private Methods
        private async Task<string> GetVerificationEmailUriAsync(ApplicationUser user, string origin)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            var route = "Account/ActivateAccount";
            var completeUrl = new Uri(string.Concat($"{origin}/", route));

            var verificationUri = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(completeUrl.ToString(), "userId", user.Id);
            verificationUri = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(verificationUri, "token", token);

            return verificationUri;
        }
        #endregion
    }
}