using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Identity.Services
{
    /// <summary>
    /// Servicio de Solo Lectura para obtener información de usuarios (Implementando segregación CQRS lógica).
    /// </summary>
    public class UserQueriesService : IUserQueriesService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMapper _mapper;
        private readonly ILogger<UserQueriesService> _logger;

        public UserQueriesService(UserManager<ApplicationUser> userManager, IMapper mapper, ILogger<UserQueriesService> logger)
        {
            _userManager = userManager;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ResponseDto<List<UserReadDto>>> GetAllAsync(bool? isActiveAccount = true)
        {
            try
            {
                var query = _userManager.Users.AsQueryable();

                if (isActiveAccount.HasValue)
                {
                    query = query.Where(u => u.IsActiveAccount == isActiveAccount.Value);
                }

                var usersFromDb = await query.ToListAsync();
                var userDtos = new List<UserReadDto>();

                foreach (var user in usersFromDb)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    var roleName = roles.FirstOrDefault() ?? "Sin Rol";

                    // Enviamos el rol dentro del contexto de AutoMapper
                    var dto = _mapper.Map<UserReadDto>(user, opt => opt.Items["Role"] = roleName);
                    userDtos.Add(dto);
                }

                return new ResponseDto<List<UserReadDto>>
                {
                    HasError = false,
                    Data = userDtos
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error inesperado al intentar obtener todos los usuarios.");
                return new ResponseDto<List<UserReadDto>>
                {
                    HasError = true,
                    Error = "Ocurrió un error interno al consultar la base de datos de usuarios."
                };
            }
        }

        public async Task<ResponseDto<List<UserReadDto>>> GetUsersByRoleAsync(string roleName, bool? isActiveAccount)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(roleName))
                {
                    return new ResponseDto<List<UserReadDto>>
                    {
                        HasError = true,
                        Error = "El nombre del rol proporcionado no es válido."
                    };
                }

                // 1. Identity ya nos devuelve un IList<ApplicationUser> (ya está en memoria)
                var usersInRole = await _userManager.GetUsersInRoleAsync(roleName);
                var filteredUsers = usersInRole.AsQueryable();

                if (isActiveAccount.HasValue)
                {
                    filteredUsers = filteredUsers.Where(u => u.IsActiveAccount == isActiveAccount.Value);
                }

                // 2. Convertimos a lista para asegurarnos de trabajar en memoria (IEnumerable)
                var usersList = filteredUsers.ToList();
                var userDtos = new List<UserReadDto>();

                // 3. Mapeamos usando un bucle clásico para evitar el conflicto del Expression Tree
                foreach (var user in usersList)
                {
                    var dto = _mapper.Map<UserReadDto>(user, opt => opt.Items["Role"] = roleName);
                    userDtos.Add(dto);
                }

                return new ResponseDto<List<UserReadDto>>
                {
                    HasError = false,
                    Data = userDtos
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error inesperado al intentar obtener los usuarios filtrados por el rol: {RoleName}.", roleName);
                return new ResponseDto<List<UserReadDto>>
                {
                    HasError = true,
                    Error = $"No se pudieron obtener los usuarios para el rol {roleName} debido a un error interno."
                };
            }
        }

        public async Task<ResponseDto<UserReadDto>> GetByIdAsync(Guid id)
        {
            try
            {
                var userFromDb = await _userManager.FindByIdAsync(id.ToString());
                if (userFromDb == null)
                {
                    return new ResponseDto<UserReadDto>
                    {
                        HasError = true,
                        Error = "El usuario solicitado no fue encontrado en el sistema."
                    };
                }

                var roles = await _userManager.GetRolesAsync(userFromDb);
                var roleName = roles.FirstOrDefault() ?? "Sin Rol";

                var userDto = _mapper.Map<UserReadDto>(userFromDb, opt => opt.Items["Role"] = roleName);

                return new ResponseDto<UserReadDto>
                {
                    HasError = false,
                    Data = userDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error inesperado al intentar obtener el usuario con ID: {UserId}.", id);
                return new ResponseDto<UserReadDto>
                {
                    HasError = true,
                    Error = "Ocurrió un error al intentar consultar los detalles de este usuario."
                };
            }
        }
    }
}