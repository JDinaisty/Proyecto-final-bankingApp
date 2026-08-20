using Application.DTOs.User;
using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using AutoMapper;
using Core.Application.DTOs.User;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services.Admin
{
    public class UserService : IUserService
    {
        private readonly IUserQueriesService _userQueriesService;
        private readonly IUserManagementService _userManagementService;
        private readonly IUserStatusService _userStatusService;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly IMapper _mapper;
        private readonly ILogger<UserService> _logger;

        public UserService(
            IUserQueriesService userQueriesService,
            IUserManagementService userManagementService,
            IUserStatusService userStatusService,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            ITransactionProcessingService transactionProcessor,
            IMapper mapper,
            ILogger<UserService> logger)
        {
            _userQueriesService = userQueriesService;
            _userManagementService = userManagementService;
            _userStatusService = userStatusService;
            _savingsReadRepo = savingsReadRepo;
            _loanReadRepo = loanReadRepo;
            _transactionProcessor = transactionProcessor;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ResponseDto<IReadOnlyList<UserViewModel>>> GetAllUsersAsync(string? roleFilter = null)
        {
            try
            {
                var response = await _userQueriesService.GetAllAsync(null);

                if (response.HasError)
                {
                    return new ResponseDto<IReadOnlyList<UserViewModel>> { HasError = true, Error = response.Error };
                }

                var users = response.Data ?? new List<UserReadDto>();

                if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "Todos")
                {
                    users = users.Where(u => u.Role.Equals(roleFilter, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                var vms = _mapper.Map<IReadOnlyList<UserViewModel>>(users.OrderByDescending(u => u.CreatedAt));
                return new ResponseDto<IReadOnlyList<UserViewModel>> { HasError = false, Data = vms };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener usuarios con rol {RoleFilter}.", roleFilter);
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

        public async Task<ResponseDto<UserViewModel>> CreateUserAsync(UserSaveViewModel vm, string origin)
        {
            try
            {
                var validRoles = new[] { "Administrador", "Cajero", "Cliente", "Comercio" };
                if (string.IsNullOrEmpty(vm.Role) || !validRoles.Contains(vm.Role, StringComparer.OrdinalIgnoreCase))
                {
                    return new ResponseDto<UserViewModel> { HasError = true, Error = "El rol especificado no es válido." };
                }

                var writeDto = _mapper.Map<UserWriteDto>(vm);
                var response = await _userManagementService.RegisterUserAsync(writeDto, origin);

                if (response.HasError)
                {
                    return new ResponseDto<UserViewModel> { HasError = true, Error = response.Error };
                }

                if (vm.Role.Equals("Cliente", StringComparison.OrdinalIgnoreCase) ||
                    vm.Role.Equals("Comercio", StringComparison.OrdinalIgnoreCase))
                {
                    var createdUsersResponse = await _userQueriesService.GetAllAsync(null);
                    var newUser = createdUsersResponse.Data?.FirstOrDefault(u => u.UserName.Equals(vm.UserName, StringComparison.OrdinalIgnoreCase));

                    if (newUser != null)
                    {
                        decimal initialAmount = vm.InitialAmount ?? 0m;
                        var newAccount = new SavingsAccount
                        {
                            Id = Guid.NewGuid(),
                            AccountNumber = await GenerateUnique9DigitNumberAsync(),
                            Balance = initialAmount,
                            Type = "Principal",
                            Status = "Activa",
                            ClientId = newUser.id,
                            CreatedAt = DateTime.UtcNow,
                            IsActive = true
                        };

                        await _transactionProcessor.CreateSavingsAccountAsync(newAccount);

                        if (initialAmount > 0)
                        {
                            var initialTx = new Transaction
                            {
                                Id = Guid.NewGuid(),
                                TransactionDate = DateTime.UtcNow,
                                Amount = initialAmount,
                                TransactionType = "CRÉDITO",
                                Origin = "APERTURA DE CUENTA",
                                Beneficiary = newAccount.AccountNumber,
                                Status = "APROBADA",
                                SavingsAccountId = newAccount.Id,
                                CreatedAt = DateTime.UtcNow,
                                IsActive = true
                            };
                            await _transactionProcessor.CreateTransactionAsync(initialTx);
                        }

                        _logger.LogInformation("Usuario y cuenta de ahorro principal creada exitosamente para {UserName} con Rol: {Role}.", vm.UserName, vm.Role);
                    }
                }
                else
                {
                    _logger.LogInformation("Usuario administrativo o de sistema creado exitosamente: {UserName} con Rol: {Role}.", vm.UserName, vm.Role);
                }

                var allCreated = await _userQueriesService.GetAllAsync(null);
                var createdUser = allCreated.Data?.FirstOrDefault(u => u.UserName == vm.UserName);
                var userVm = _mapper.Map<UserViewModel>(createdUser);

                return new ResponseDto<UserViewModel> { HasError = false, Data = userVm };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el usuario {UserName} con Rol {Role}.", vm.UserName, vm.Role);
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

                decimal additionalAmount = vm.AdditionalAmount ?? 0m;

                if (vm.Role.Equals("Cliente", StringComparison.OrdinalIgnoreCase) && additionalAmount > 0 && Guid.TryParse(id, out Guid clientGuidId))
                {
                    var allSavings = await _savingsReadRepo.GetAllAsync();
                    var principalAccount = allSavings.FirstOrDefault(a => a.ClientId == clientGuidId && a.Type == "Principal" && a.Status == "Activa");

                    if (principalAccount != null)
                    {
                        await _transactionProcessor.UpdateSavingsAccountBalanceAsync(principalAccount.Id, additionalAmount, isCredit: true);

                        var creditTx = new Transaction
                        {
                            Id = Guid.NewGuid(),
                            TransactionDate = DateTime.UtcNow,
                            Amount = additionalAmount,
                            TransactionType = "CRÉDITO",
                            Origin = "ACCIÓN ADMINISTRATIVA",
                            Beneficiary = principalAccount.AccountNumber,
                            Status = "APROBADA",
                            SavingsAccountId = principalAccount.Id,
                            CreatedAt = DateTime.UtcNow,
                            IsActive = true
                        };
                        await _transactionProcessor.CreateTransactionAsync(creditTx);

                        _logger.LogInformation("Monto adicional de {Amount} acreditado a la cuenta principal de cliente ID: {ClientId}.", additionalAmount, id);
                    }
                }

                _logger.LogInformation("Perfil del usuario {UserId} modificado correctamente.", id);

                var userResponse = await _userQueriesService.GetByIdAsync(Guid.Parse(id));
                var userVm = _mapper.Map<UserViewModel>(userResponse.Data);

                return new ResponseDto<UserViewModel> { HasError = false, Data = userVm };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al intentar actualizar el usuario {UserId}.", id);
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
                    _logger.LogInformation("Usuario {UserId} desactivado correctamente.", guidId);
                }
                else
                {
                    statusResponse = await _userStatusService.ActivateAsync(guidId);
                    _logger.LogInformation("Usuario {UserId} activado correctamente.", guidId);
                }

                return statusResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico al cambiar el estado del usuario {UserId}.", id);
                return new ResponseDto { HasError = true, Error = "Error interno al modificar el estado del usuario." };
            }
        }

        private async Task<string> GenerateUnique9DigitNumberAsync()
        {
            var random = new Random();
            string newNumber;
            bool exists;

            do
            {
                newNumber = random.Next(100000000, 999999999).ToString();

                var allSavings = await _savingsReadRepo.GetAllAsync();
                var allLoans = await _loanReadRepo.GetAllAsync();

                exists = allSavings.Any(s => s.AccountNumber == newNumber) ||
                         allLoans.Any(l => l.LoanNumber == newNumber);

            } while (exists);

            return newNumber;
        }
    }
}