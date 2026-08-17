using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class SavingsAccountService : ISavingsAccountService
    {
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IGenericReadRepository<Loan> _loanReadRepo;
        private readonly IUserQueriesService _userQueriesService;

        public SavingsAccountService(
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IGenericReadRepository<Loan> loanReadRepo,
            IUserQueriesService userQueriesService)
        {
            _savingsWriteRepo = savingsWriteRepo;
            _savingsReadRepo = savingsReadRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _loanReadRepo = loanReadRepo;
            _userQueriesService = userQueriesService;
        }

        public async Task<ResponseDto> AssignSecondaryAccountAsync(SavingsAccountSaveViewModel vm, string adminUserName)
        {
            var response = new ResponseDto { HasError = false };

            // 1. Validar que el cliente exista y esté activo
            var clientR = await _userQueriesService.GetByIdAsync(vm.ClientId);
            var client = clientR.Data;
            if (client == null || !client.IsActive)
            {
                response.HasError = true;
                response.Error = "Solo se puede asignar cuentas de ahorro a clientes activos.";
                return response;
            }

            // 2. Validar que tenga una cuenta principal activa
            var allSavings = await _savingsReadRepo.GetAllAsync();
            var hasActivePrincipal = allSavings.Any(s => s.ClientId == vm.ClientId && s.Type == "Principal" && s.Status == "Activa");

            if (!hasActivePrincipal)
            {
                response.HasError = true;
                response.Error = "El cliente debe tener una cuenta de ahorro principal activa antes de asignarle una cuenta secundaria.";
                return response;
            }

            // 3. Crear la nueva cuenta
            var newAccount = new SavingsAccount
            {
                AccountNumber = await GenerateUnique9DigitNumberAsync(),
                Balance = vm.InitialBalance,
                Type = "Secundaria",
                Status = "Activa",
                ClientId = vm.ClientId
            };

            await _savingsWriteRepo.CreateAsync(newAccount);

            // 4. Registrar transacción inicial si el balance es mayor a cero
            if (vm.InitialBalance > 0)
            {
                var initialTx = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.InitialBalance,
                    TransactionType = "CRÉDITO",
                    Origin = "APERTURA DE CUENTA",
                    Beneficiary = newAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = newAccount.Id
                };
                await _transactionWriteRepo.CreateAsync(initialTx);
            }

            response.Error = "Cuenta secundaria asignada correctamente.";
            return response;
        }

        public async Task<ResponseDto> CancelAccountAsync(Guid accountId)
        {
            var response = new ResponseDto { HasError = false };

            var allSavings = await _savingsReadRepo.GetAllAsync();
            var accountToCancel = allSavings.FirstOrDefault(a => a.Id == accountId);

            // Validaciones de negocio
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

            // Buscar la cuenta principal para transferir fondos
            var principalAccount = allSavings.FirstOrDefault(s => s.ClientId == accountToCancel.ClientId && s.Type == "Principal" && s.Status == "Activa");

            if (principalAccount == null)
            {
                response.HasError = true;
                response.Error = "No es posible cancelar la cuenta porque el cliente no tiene una cuenta principal activa para recibir los fondos.";
                return response;
            }

            // Transferencia de balance
            if (accountToCancel.Balance > 0)
            {
                decimal transferAmount = accountToCancel.Balance;

                // 1. Débito a la cuenta que se cancela
                var debitTx = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = transferAmount,
                    TransactionType = "DÉBITO",
                    Origin = accountToCancel.AccountNumber,
                    Beneficiary = principalAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = accountToCancel.Id
                };

                // 2. Crédito a la cuenta principal
                var creditTx = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = transferAmount,
                    TransactionType = "CRÉDITO",
                    Origin = accountToCancel.AccountNumber,
                    Beneficiary = principalAccount.AccountNumber,
                    Status = "APROBADA",
                    SavingsAccountId = principalAccount.Id
                };

                await _transactionWriteRepo.CreateAsync(debitTx);
                await _transactionWriteRepo.CreateAsync(creditTx);

                // Aumentar balance en la principal
                await _savingsWriteRepo.UpdateAsync(principalAccount.Id, p =>
                {
                    p.Balance += transferAmount;
                });
            }

            // Cancelar la cuenta secundaria y llevar balance a 0
            await _savingsWriteRepo.UpdateAsync(accountToCancel.Id, a =>
            {
                a.Balance = 0;
                a.Status = "Cancelada";
            });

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