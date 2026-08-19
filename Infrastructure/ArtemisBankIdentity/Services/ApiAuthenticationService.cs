using ArtemisBankLogic.DTOs.Api;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Identiti;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Identity.Services
{
    public class ApiAuthenticationService : IApiAuthenticationService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;

        public ApiAuthenticationService(UserManager<ApplicationUser> userManager, IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public async Task<ResponseDto<object>> AuthenticateApiAsync(AuthenticationRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.UserName)
                       ?? await _userManager.FindByNameAsync(request.UserName);

            if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
                return new ResponseDto<object> { HasError = true, Error = "Los datos de acceso son inválidos." };

            if (!user.IsActiveAccount)
                return new ResponseDto<object> { HasError = true, Error = "Su cuenta se encuentra inactiva. Debe activar su cuenta antes de iniciar sesión." };

            var roles = await _userManager.GetRolesAsync(user);

            if (!roles.Contains("Comercio") && !roles.Contains("Administrador"))
                return new ResponseDto<object> { HasError = true, Error = "Acceso denegado. No tiene permisos para utilizar este recurso." };

            var token = GenerateJwtToken(user, roles);

            return new ResponseDto<object> { HasError = false, Data = new { jwt = token } };
        }

        private string GenerateJwtToken(ApplicationUser user, IList<string> roles)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty)
            };

            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JWTSettings:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["JWTSettings:Issuer"],
                audience: _configuration["JWTSettings:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["JWTSettings:DurationInMinutes"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
