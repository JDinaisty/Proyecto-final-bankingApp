using Application.DTOs;
using Application.DTOs.User;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using AutoMapper; // Inyectamos AutoMapper
using Core.Application.Interfaces.Identiti;
using Domain.ValueObjects;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace Identity.Services
{
    /// <summary>
    /// Servicio responsable de las operaciones CRUD de escritura sobre las cuentas de usuario.
    /// </summary>
    public class UserManagementService : IUserManagementService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly IMapper _mapper;

        public UserManagementService(UserManager<ApplicationUser> userManager, IEmailService emailService, IMapper mapper)
        {
            _userManager = userManager;
            _emailService = emailService;
            _mapper = mapper;
        }

        public async Task<ResponseDto> RegisterUserAsync(UserWriteDto saveDto, string origin)
        {
            ResponseDto responseDto = new() { HasError = false };

            var userName = await _userManager.FindByNameAsync(saveDto.UserName);
            if (userName != null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Nombre de usuario no válido, seleccione otro";
                return responseDto;
            }

            var userEmail = await _userManager.FindByEmailAsync(saveDto.Email);
            if (userEmail != null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Usted ya posee una cuenta";
                return responseDto;
            }

            ApplicationUser user = _mapper.Map<ApplicationUser>(saveDto);

            user.EmailConfirmed = false;

            if (saveDto.Role == "Administrador" || saveDto.Role == "Desarrollador")
            {
                user.IsActiveAccount = true;
                user.EmailConfirmed = true; // Para que no necesite correo de activación
            }
            else
            {
                user.IsActiveAccount = false;
            }

            var result = await _userManager.CreateAsync(user, saveDto.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, saveDto.Role);

                // Solo enviamos correo si NO es admin/desarrollador (porque no requieren correo de activación)
                if (saveDto.Role != "Administrador" && saveDto.Role != "Desarrollador")
                {
                    string verificationUri = await GetVerificationEmailUriAsync(user, origin);

                    await _emailService.SendAsync(new EmailRequestDto()
                    {
                        To = saveDto.Email,
                        Subject = "Email verification",
                        HtmlBody = _emailService.HtmlBodyCreateDefault(user.UserName, verificationUri)
                    });
                }

                return responseDto;
            }
            else
            {
                var errorMessages = string.Join("<br/>", result.Errors.Select(e => e.Description));
                responseDto.HasError = true;
                responseDto.Error = $"Error de registro: {errorMessages}";
                return responseDto;
            }
        }

        public async Task<ResponseDto> UpdateUserAsync(UserUpdateWriteDto saveDto, string origin)
        {
            ResponseDto responseDto = new() { HasError = false };

            var user = await _userManager.FindByNameAsync(saveDto.UserName);
            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Esta cuenta no existe";
                return responseDto;
            }

            _mapper.Map(saveDto, user);

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                return responseDto;
            }
            else
            {
                responseDto.HasError = true;
                responseDto.Error = $"Ocurrió un error al editar el usuario";
                return responseDto;
            }
        }

        public async Task<ResponseDto> DeleteAsync(Guid id)
        {
            ResponseDto responseDto = new() { HasError = false };
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Esta cuenta no está registrada";
                return responseDto;
            }

            await _userManager.DeleteAsync(user);
            return responseDto;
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