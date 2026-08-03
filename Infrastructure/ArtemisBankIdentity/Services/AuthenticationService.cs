using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identiti;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;

namespace Identity.Services
{
    /// <summary>
    /// Servicio responsable exclusivamente del inicio y cierre de sesión de los usuarios.
    /// </summary>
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

            // 1. Intentar buscar por correo electrónico primero
            var user = await _userManager.FindByEmailAsync(loginDto.UsernameOrEmail);

            // 2. Si no se encontró por correo, intentar buscar por nombre de usuario
            if (user == null)
            {
                user = await _userManager.FindByNameAsync(loginDto.UsernameOrEmail);
            }

            // Si después de ambas búsquedas sigue siendo null, el usuario no existe
            if (user == null)
            {
                responseDto.HasError = true;
                responseDto.Error = $"El correo/usuario o la contraseña son incorrectos.";
                return responseDto;
            }

            // 3. Verificar si confirmó su correo
            if (!user.EmailConfirmed)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Su cuenta se encuentra inactiva. Debe activarla mediante el enlace enviado a su correo electrónico.";
                return responseDto;
            }

            // 4. Verificar si la cuenta está bloqueada/inactiva administrativamente
            if (!user.IsActiveAccount)
            {
                responseDto.HasError = true;
                responseDto.Error = $"Su cuenta ha sido bloqueada. Por favor contacte al administrador del sistema.";
                return responseDto;
            }

            // 5. Proceder con el intento de inicio de sesión con contraseña
            var result = await _signInManager.PasswordSignInAsync(user.UserName ?? "", loginDto.Password, false, true);

            if (result.IsLockedOut)
            {
                responseDto.HasError = true;
                responseDto.Error = "La cuenta se encuentra bloqueada temporalmente debido a varios intentos fallidos. Inténtelo nuevamente en 15 minutos o restablezca su contraseña.";
                return responseDto;
            }
            if (!result.Succeeded)
            {
                responseDto.HasError = true;
                responseDto.Error = $"El correo/usuario o la contraseña son incorrectos.";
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