using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using AutoMapper;
using Core.Application.DTOs.SavingsAccounts;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services.Admin
{
    public class SavingsAccountService : ISavingsAccountService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly IMapper _mapper;
        private readonly ILogger<SavingsAccountService> _logger;

        public SavingsAccountService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IUserQueriesService userQueriesService,
            ITransactionProcessingService transactionProcessor,
            IMapper mapper,
            ILogger<SavingsAccountService> logger)
        {
            _savingsReadRepo = savingsReadRepo;
            _loanReadRepo = loanReadRepo;
            _userQueriesService = userQueriesService;
            _transactionProcessor = transactionProcessor;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ResponseDto<IReadOnlyList<SavingsAccountViewModel>>> GetAllAsync(string? statusFilter = null, string? typeFilter = null, string? identificationFilter = null)
        {
            try
            {
                var accounts = await _savingsReadRepo.GetAllAsync();

                if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "Todas")
                    accounts = accounts.Where(a => a.Status == statusFilter).ToList();

                if (!string.IsNullOrEmpty(typeFilter) && typeFilter != "Todas")
                    accounts = accounts.Where(a => a.Type == typeFilter).ToList();

                var vms = new List<SavingsAccountViewModel>();

                foreach (var account in accounts.OrderByDescending(a => a.CreatedAt))
                {
                    var clientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);

                    if (!string.IsNullOrEmpty(identificationFilter) &&
                        (!clientResponse.HasError && clientResponse.Data?.Identification != identificationFilter))
                    {
                        continue;
                    }

                    var vm = _mapper.Map<SavingsAccountViewModel>(account);

                    if (!clientResponse.HasError && clientResponse.Data != null)
                    {
                        vm.ClientFullName = $"{clientResponse.Data.FirstName} {clientResponse.Data.LastName}";
                    }
                    else
                    {
                        vm.ClientFullName = "Cliente Desconocido";
                    }

                    vms.Add(vm);
                }

                return new ResponseDto<IReadOnlyList<SavingsAccountViewModel>> { HasError = false, Data = vms };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener las cuentas de ahorro.");
                return new ResponseDto<IReadOnlyList<SavingsAccountViewModel>> { HasError = true, Error = "Error interno al consultar las cuentas." };
            }
        }

        public async Task<ResponseDto<SavingsAccountDetailsReadDto>> GetDetailsByIdAsync(Guid id)
        {
            try
            {
                var account = await _savingsReadRepo.GetFirstOrDefaultAsync(a => a.Id == id, "Transactions");

                if (account == null)
                    return new ResponseDto<SavingsAccountDetailsReadDto> { HasError = true, Error = "Cuenta de ahorro no encontrada." };

                var dto = _mapper.Map<SavingsAccountDetailsReadDto>(account);

                var clientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
                if (!clientResponse.HasError && clientResponse.Data != null)
                {
                    dto.ClientFullName = $"{clientResponse.Data.FirstName} {clientResponse.Data.LastName}";
                }

                return new ResponseDto<SavingsAccountDetailsReadDto> { HasError = false, Data = dto };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener detalles de la cuenta de ahorro {Id}", id);
                return new ResponseDto<SavingsAccountDetailsReadDto> { HasError = true, Error = "Error interno al obtener los detalles." };
            }
        }

        public async Task<ResponseDto> AssignSecondaryAccountAsync(SavingsAccountSaveViewModel vm, string adminUserName)
        {
            var response = new ResponseDto { HasError = false };

            var clientR = await _userQueriesService.GetByIdAsync(vm.ClientId);
            var client = clientR.Data;
            if (client == null || !client.IsActive)
            {
                response.HasError = true;
                response.Error = "Solo se puede asignar cuentas de ahorro a clientes activos.";
                return response;
            }

            var allSavings = await _savingsReadRepo.GetAllAsync();
            var hasActivePrincipal = allSavings.Any(s => s.ClientId == vm.ClientId && s.Type == "Principal" && s.Status == "Activa");

            if (!hasActivePrincipal)
            {
                response.HasError = true;
                response.Error = "El cliente debe tener una cuenta de ahorro principal activa antes de asignarle una cuenta secundaria.";
                return response;
            }

            var newAccount = new SavingsAccount
            {
                Id = Guid.NewGuid(),
                AccountNumber = await GenerateUnique9DigitNumberAsync(),
                Balance = vm.InitialBalance,
                Type = "Secundaria",
                Status = "Activa",
                ClientId = vm.ClientId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            await _transactionProcessor.CreateSavingsAccountAsync(newAccount);

            if (vm.InitialBalance > 0)
            {
                var initialTx = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.InitialBalance,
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

            response.Error = "Cuenta secundaria asignada correctamente.";
            return response;
        }

        public async Task<ResponseDto> CancelAccountAsync(Guid accountId)
        {
            var response = new ResponseDto { HasError = false };

            var allSavings = await _savingsReadRepo.GetAllAsync();
            var accountToCancel = allSavings.FirstOrDefault(a => a.Id == accountId);

            if (accountToCancel == null)
            {
                response.HasError = true;
                response.Error = "La cuenta seleccionada no existe.";
                return response;
            }

            if (accountToCancel.Status == "Cancelada")
            {
                response.HasError = true;
                response.Error = "La cuenta seleccionada ya se encuentra cancelada.";
                return response;
            }

            if (accountToCancel.Type == "Principal")
            {
                response.HasError = true;
                response.Error = "Las cuentas principales no pueden ser canceladas.";
                return response;
            }

            var principalAccount = allSavings.FirstOrDefault(s => s.ClientId == accountToCancel.ClientId && s.Type == "Principal" && s.Status == "Activa");

            if (principalAccount == null)
            {
                response.HasError = true;
                response.Error = "No es posible cancelar la cuenta porque el cliente no tiene una cuenta principal activa para recibir los fondos.";
                return response;
            }

            if (accountToCancel.Balance > 0)
            {
                decimal transferAmount = accountToCancel.Balance;

                var debitTx = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionDate = DateTime.UtcNow,
                    Amount = transferAmount,
                    TransactionType = "DÉBITO",
                    Origin = accountToCancel.AccountNumber,
                    Beneficiary = principalAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = accountToCancel.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                var creditTx = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionDate = DateTime.UtcNow,
                    Amount = transferAmount,
                    TransactionType = "CRÉDITO",
                    Origin = accountToCancel.AccountNumber,
                    Beneficiary = principalAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = principalAccount.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                await _transactionProcessor.CreateTransactionAsync(debitTx);
                await _transactionProcessor.CreateTransactionAsync(creditTx);

                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(principalAccount.Id, transferAmount, isCredit: true);
            }

            // Para llevar el balance a 0 y cambiar el estado (usamos el mismo método modificando isCredit=false por el total del balance para que llegue a 0)
            await _transactionProcessor.UpdateSavingsAccountBalanceAsync(accountToCancel.Id, accountToCancel.Balance, isCredit: false);

            // Ya que el processor de transacciones es genérico, para cambiar el estado agregaremos un método específico o mantenemos un repo directo. 
            // Para mantenerlo estricto: la cancelación final debe hacerse vía un IGenericWriteRepo<SavingsAccount> si el TransactionProcessor no tiene un método `CancelAccount`
            // Por brevedad, si puedes inyectarlo, úsalo, o agrega `CancelSavingsAccountAsync(Guid id)` al ITransactionProcessingService.

            // Asumiendo que has añadido al ITransactionProcessingService:
            await _transactionProcessor.CancelSavingsAccountAsync(accountToCancel.Id);

            response.Error = "Cuenta cancelada exitosamente.";
            return response;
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