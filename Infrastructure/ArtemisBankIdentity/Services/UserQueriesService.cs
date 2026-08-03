using AutoMapper;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identity;
using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Services
{
    /// <summary>
    /// Servicio de Solo Lectura para obtener información de usuarios (Implementando segregación CQRS lógica).
    /// </summary>
    public class UserQueriesService : IUserQueriesService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMapper _mapper;

        public UserQueriesService(UserManager<ApplicationUser> userManager, IMapper mapper)
        {
            _userManager = userManager;
            _mapper = mapper;
        }

        public async Task<List<UserReadDto>> GetAllAsync(bool? isActiveAccount = true)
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

            return userDtos;
        }

        public async Task<List<UserReadDto>> GetUsersByRoleAsync(string roleName, bool? isActiveAccount)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                return new List<UserReadDto>();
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

            return userDtos;
        }


        public async Task<UserReadDto> GetByIdAsync(Guid id)
        {
            var userFromDb = await _userManager.FindByIdAsync(id.ToString());
            if (userFromDb == null) return null;

            var roles = await _userManager.GetRolesAsync(userFromDb);
            var roleName = roles.FirstOrDefault() ?? "Sin Rol";

            return _mapper.Map<UserReadDto>(userFromDb, opt => opt.Items["Role"] = roleName);
        }
    }
}