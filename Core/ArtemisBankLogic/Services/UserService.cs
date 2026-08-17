using Application.DTOs.User;
using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.UserVM;
using AutoMapper;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Core.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUserQueriesService _userQueriesService;
        private readonly IUserManagementService _userManagementService;
        private readonly IUserStatusService _userStatusService;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IMapper _mapper;
        private readonly ILogger<UserService> _logger;

        public UserService(
            IUserQueriesService userQueriesService,
            IUserManagementService userManagementService,
            IUserStatusService userStatusService,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IMapper mapper,
            ILogger<UserService> logger)
        {
            _userQueriesService = userQueriesService;
            _userManagementService = userManagementService;
            _userStatusService = userStatusService;
            _savingsWriteRepo = savingsWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ResponseDto<IReadOnlyList<UserViewModel>>> GetAllUsersAsync(string? roleFilter = null)
        {
            try
            {
                var response = await _userQueriesService.GetAllAsync(null); // null = trae todos (activos e inactivos)

                if (response.HasError)
                {
                    return new ResponseDto<IReadOnlyList<UserViewModel>> { HasError = true, Error = response.Error };
                }

                // Filtrar comercios según el requerimiento
                var users = response.Data?.Where(u => u.Role != "Comercio").ToList() ?? new List<UserReadDto>();

                if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "Todos")
                {
                    users = users.Where(u => u.Role == roleFilter).ToList();
                }

                var vms = _mapper.Map<IReadOnlyList<UserViewModel>>(users.OrderByDescending(u => u.CreatedAt));
                return new ResponseDto<IReadOnlyList<UserViewModel>> { HasError = false, Data = vms };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener usuarios.");
                return new ResponseDto<IReadOnlyList<UserViewModel>> { HasError = true, Error = "Ocurrió un error inesperado al obtener los usuarios." };
            }
        }

        public async Task<ResponseDto<UserSaveViewModel>> GetUserByIdAsync(string id)
        {
            try
            {
                if (!Guid.TryParse(id, out var guidId))
                {
                    return new ResponseDto<UserSaveViewModel> { HasError = true, Error = "El ID proporcionado no es válido." };
                }

                var response = await _userQueriesService.GetByIdAsync(guidId);

                if (response.HasError)
                {
                    return new ResponseDto<UserSaveViewModel> { HasError = true, Error = response.Error };
                }

                var vm = _mapper.Map<UserSaveViewModel>(response.Data);
                return new ResponseDto<UserSaveViewModel> { HasError = false, Data = vm };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el usuario con ID {UserId}", id);
                return new ResponseDto<UserSaveViewModel> { HasError = true, Error = "Error interno al consultar el usuario." };
            }
        }

        public async Task<ResponseDto<UserViewModel>> CreateUserAsync(UserSaveViewModel vm)
        {
            try
            {
                var writeDto = _mapper.Map<UserWriteDto>(vm);

                // Usamos un origin por defecto ya que la firma original no lo incluye. 
                // En un caso real se pasaría desde el Request en el controlador.
                var response = await _userManagementService.RegisterUserAsync(writeDto, "https://localhost");

                if (response.HasError)
                {
                    return new ResponseDto<UserViewModel> { HasError = true, Error = response.Error };
                }

                // Aquí iría la lógica adicional de Dominio como crear la Cuenta de Ahorro principal (para clientes).
                return new ResponseDto<UserViewModel> { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear usuario.");
                return new ResponseDto<UserViewModel> { HasError = true, Error = "Error interno al crear usuario." };
            }
        }

        public async Task<ResponseDto<UserViewModel>> UpdateUserAsync(string id, UserSaveViewModel vm)
        {
            try
            {
                var updateDto = _mapper.Map<UserUpdateWriteDto>(vm);

                var response = await _userManagementService.UpdateUserAsync(updateDto, "https://localhost");

                if (response.HasError)
                {
                    return new ResponseDto<UserViewModel> { HasError = true, Error = response.Error };
                }

                return new ResponseDto<UserViewModel> { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar usuario.");
                return new ResponseDto<UserViewModel> { HasError = true, Error = "Error interno al actualizar usuario." };
            }
        }

        public async Task<ResponseDto> ToggleUserStatusAsync(string id)
        {
            try
            {
                if (!Guid.TryParse(id, out var guidId))
                    return new ResponseDto { HasError = true, Error = "ID de usuario inválido." };

                var userResponse = await _userQueriesService.GetByIdAsync(guidId);

                if (userResponse.HasError || userResponse.Data == null)
                    return new ResponseDto { HasError = true, Error = "Usuario no encontrado." };

                ResponseDto statusResponse;

                if (userResponse.Data.IsActive)
                {
                    statusResponse = await _userStatusService.DesactivateAsync(guidId);
                }
                else
                {
                    statusResponse = await _userStatusService.ActivateAsync(guidId);
                }

                return statusResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar el estado del usuario.");
                return new ResponseDto { HasError = true, Error = "Error interno al modificar el estado del usuario." };
            }
        }
    }
}