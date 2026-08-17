using Application.DTOs.User;
using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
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
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IMapper _mapper;
        private readonly ILogger<UserService> _logger;

        public UserService(
            IUserQueriesService userQueriesService,
            IUserManagementService userManagementService,
            IUserStatusService userStatusService,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IMapper mapper,
            ILogger<UserService> logger)
        {
            _userQueriesService = userQueriesService;
            _userManagementService = userManagementService;
            _userStatusService = userStatusService;
            _savingsWriteRepo = savingsWriteRepo;
            _savingsReadRepo = savingsReadRepo;
            _loanReadRepo = loanReadRepo;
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

                // Lógica de Dominio: crear la Cuenta de Ahorro principal (para clientes).
                if (vm.Role == "Cliente")
                {
                    // Asumimos que RegisterUserAsync devuelve el ID del nuevo usuario en el Error
                    // o lo obtienes consultando el UserName justo después.
                    // Ajusta esta consulta de cliente según tu IUserQueriesService (buscando por UserName es lo más seguro aquí)
                    var createdUsersResponse = await _userQueriesService.GetAllAsync(null);
                    var newClient = createdUsersResponse.Data?.FirstOrDefault(u => u.UserName == vm.UserName);

                    if (newClient != null)
                    {
                        decimal initialAmount = vm.InitialAmount ?? 0m;

                        var newAccount = new SavingsAccount
                        {
                            Id = Guid.NewGuid(),
                            AccountNumber = await GenerateUnique9DigitNumberAsync(),
                            Balance = initialAmount,
                            Type = "Principal",
                            Status = "Activa",
                            ClientId = newClient.Id,
                            CreatedAt = DateTime.UtcNow,
                            IsActive = true
                        };

                        await _savingsWriteRepo.CreateAsync(newAccount);

                        if (vm.InitialAmount > 0)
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
                            await _transactionWriteRepo.CreateAsync(initialTx);
                        }
                    }
                }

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

                decimal additionalAmount = vm.AdditionalAmount ?? 0m;
                // Lógica para añadir monto adicional si el usuario es cliente
                if (vm.Role == "Cliente" && vm.AdditionalAmount > 0 && Guid.TryParse(id, out Guid clientGuidId))
                {
                    var allSavings = await _savingsReadRepo.GetAllAsync();
                    var principalAccount = allSavings.FirstOrDefault(a => a.ClientId == clientGuidId && a.Type == "Principal" && a.Status == "Activa");

                    if (principalAccount != null)
                    {
                        await _savingsWriteRepo.UpdateAsync(principalAccount.Id, a => a.Balance += additionalAmount);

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
                        await _transactionWriteRepo.CreateAsync(creditTx);
                    }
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