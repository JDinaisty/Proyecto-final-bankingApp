using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identiti;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;

namespace Identity.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AuthenticationService(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        public async Task<ResponseDto> AutenticateAsync(LoginDto loginDto)
        {
            ResponseDto responseDto = new() { HasError = false };

            var user = await _userManager.FindByEmailAsync(loginDto.UsernameOrEmail)
                       ?? await _userManager.FindByNameAsync(loginDto.UsernameOrEmail);

            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = "Los datos de acceso son inválidos.";
                return responseDto;
            }

            if (!user.EmailConfirmed || !user.IsActiveAccount)
            {
                responseDto.HasError = true;
                responseDto.Error = "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electrónico registrado para poder acceder al sistema.";
                return responseDto;
            }

            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Comercio") || (!roles.Contains("Administrador") && !roles.Contains("Cajero") && !roles.Contains("Cliente")))
            {
                responseDto.HasError = true;
                responseDto.Error = "Este usuario no tiene permisos para acceder a la aplicación web.";
                return responseDto;
            }

            var result = await _signInManager.PasswordSignInAsync(user.UserName ?? "", loginDto.Password, false, true);

            if (!result.Succeeded)
            {
                responseDto.HasError = true;
                responseDto.Error = "Los datos de acceso son inválidos.";
                return responseDto;
            }

            return responseDto;
        }

        public async Task SingOutAsync()
        {
            await _signInManager.SignOutAsync();
        }
    }
}