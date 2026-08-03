using Application.DTOs;
using Application.DTOs.User;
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
    /// Servicio responsable de la gestión de credenciales (Cambio, Olvido y Reseteo de Contraseña).
    /// </summary>
    public class CredentialRecoveryService : ICredentialRecoveryService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public CredentialRecoveryService(UserManager<ApplicationUser> userManager, IEmailService emailService)
        {
            _userManager = userManager;
            _emailService = emailService;
        }

        public async Task<ResponseDto> ChangePasswordAsync(ChangePasswordDto dto)
        {
            ResponseDto response = new() { HasError = false };
            if (dto == null || string.IsNullOrWhiteSpace(dto.OldPassword) || string.IsNullOrWhiteSpace(dto.NewPassword))
            {
                response.HasError = true;
                response.Error = $"Envíe todos los valores";
                return response;
            }

            var user = await _userManager.FindByNameAsync(dto.UserName);

            if (user != null)
            {
                var result = await _userManager.ChangePasswordAsync(user, dto.OldPassword, dto.NewPassword);

                if (result.Succeeded)
                {
                    return response;
                }
                else
                {
                    response.HasError = true;
                    response.Error = $"Asegúrese de rellenar todos los campos correctamente";
                    return response;
                }
            }
            else
            {
                response.HasError = true;
                response.Error = $"El usuario no existe";
                return response;
            }
        }

        public async Task<ResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto requestDto)
        {
            ResponseDto responseDto = new() { HasError = false };
            var user = await _userManager.FindByNameAsync(requestDto.UserName);
            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Esta cuenta no está registrada";
                return responseDto;
            }

            string resetUri = await GetResetPasswordUriAsync(user, requestDto.origin);

            await _emailService.SendAsync(new EmailRequestDto()
            {
                To = user.Email,
                HtmlBody = _emailService.HtmlBodyResetDefault(user.UserName, resetUri),
                Subject = "Reset Password"
            });

            return responseDto;
        }

        public async Task<ResponseDto> ResetPasswordAsync(ResetPasswordRequestDto requestDto)
        {
            ResponseDto responseDto = new() { HasError = false };
            var user = await _userManager.FindByIdAsync(requestDto.UserId);
            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Esta cuenta no está registrada";
                return responseDto;
            }

            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(requestDto.token));
            var result = await _userManager.ResetPasswordAsync(user, token, requestDto.NewPassword);

            if (!result.Succeeded)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Ocurrió un error con el cambio de contraseña";
                return responseDto;
            }

            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);

            return responseDto;
        }

        #region Private Methods
        private async Task<string> GetResetPasswordUriAsync(ApplicationUser user, string origin)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            var route = "Account/ResetPassword";
            var completeUrl = new Uri(string.Concat($"{origin}/", route));

            var resetUri = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(completeUrl.ToString(), "userId", user.Id);
            resetUri = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(resetUri, "token", token);

            return resetUri;
        }
        #endregion
    }
}