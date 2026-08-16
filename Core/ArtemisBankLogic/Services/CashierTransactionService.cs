using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class CashierTransactionService : ICashierTransactionService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public CashierTransactionService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService)
        {
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
        }

        public async Task<(bool HasError, string ErrorMessage, DepositConfirmViewModel? Data)> ValidateDepositAsync(DepositViewModel vm)
        {
            if (vm.Amount <= 0)
                return (true, "El monto a depositar debe ser mayor que cero.", null);

            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.AccountNumber == vm.DestinationAccountNumber && a.Status == "Activa");

            if (account == null)
                return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            var client = await _userQueriesService.GetByIdAsync(account.ClientId);

            var data = new DepositConfirmViewModel
            {
                AccountId = account.Id,
                AccountNumber = account.AccountNumber,
                OwnerName = $"{client.FirstName} {client.LastName}",
                Amount = vm.Amount,
                ClientEmail = client.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessDepositAsync(DepositConfirmViewModel vm, string cashierId)
        {
            var response = new ResponseDto { HasError = false };

            // 1. Actualizar balance de la cuenta destino
            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.Id == vm.AccountId);

            if (account != null)
            {
                // CORREGIDO: Usando la expresión lambda (Action) que pide tu arquitectura
                await _savingsWriteRepo.UpdateAsync(account.Id, a =>
                {
                    a.Balance += vm.Amount;
                });

                // 2. Registrar la transacción
                Guid.TryParse(cashierId, out Guid cashierGuid);
                var transaction = new Transaction
                {
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "CRÉDITO",
                    Origin = "DEPÓSITO",
                    Beneficiary = vm.AccountNumber,
                    Status = "APROBADA",
                    CashierId = cashierGuid,
                    SavingsAccountId = account.Id
                };

                await _transactionWriteRepo.CreateAsync(transaction);
            }

            // 3. Enviar correo al cliente
            try
            {
                string last4Digits = vm.AccountNumber.Substring(vm.AccountNumber.Length - 4);
                string subject = $"Depósito realizado a su cuenta {last4Digits}";
                string body = $@"
                    <h3>Depósito realizado a su cuenta {last4Digits}</h3>
                    <p>Hola <strong>{vm.OwnerName}</strong>,</p>
                    <p>Se ha realizado un depósito a su cuenta terminada en <strong>{last4Digits}</strong>.</p>
                    <p><strong>Monto depositado:</strong> RD${vm.Amount:N2}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>
                    <p><i>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</i></p>";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = vm.ClientEmail,
                    Subject = subject,
                    HtmlBody = body
                });

                response.Error = "Depósito realizado exitosamente.";
            }
            catch
            {
                response.Error = "El depósito fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
            }

            return response;
        }
    }
}