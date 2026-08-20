using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Casher;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class CashierDepositService : ICashierDepositService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly ILogger<CashierDepositService> _logger;

        public CashierDepositService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor,
            ILogger<CashierDepositService> logger)
        {
            _savingsReadRepo = savingsReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
            _logger = logger;
        }

        public async Task<(bool HasError, string ErrorMessage, DepositConfirmViewModel? Data)> ValidateDepositAsync(DepositViewModel vm)
        {
            if (vm.Amount <= 0) return (true, "El monto a depositar debe ser mayor que cero.", null);

            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.AccountNumber == vm.DestinationAccountNumber && a.Status == "Activa");

            if (account == null) return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            var clientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var client = clientResponse.Data;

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
            try
            {
                var response = new ResponseDto { HasError = false };
                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var account = allAccounts.FirstOrDefault(a => a.Id == vm.AccountId);

                if (account != null)
                {
                    await _transactionProcessor.UpdateSavingsAccountBalanceAsync(account.Id, vm.Amount, isCredit: true);

                    Guid.TryParse(cashierId, out Guid cashierGuid);
                    var transaction = new Transaction
                    {
                        Id = Guid.NewGuid(),
                        TransactionDate = DateTime.UtcNow,
                        Amount = vm.Amount,
                        TransactionType = "CRÉDITO",
                        Origin = "DEPÓSITO",
                        Beneficiary = vm.AccountNumber,
                        Status = "APROBADA",
                        CashierId = cashierGuid,
                        SavingsAccountId = account.Id,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };

                    await _transactionProcessor.CreateTransactionAsync(transaction);

                    _logger.LogInformation("Depósito procesado exitosamente en la cuenta {AccountNumber}. Monto: {Amount}. Cajero: {CashierId}",
                        vm.AccountNumber, vm.Amount, cashierId);
                }

                try
                {
                    string last4Digits = vm.AccountNumber.Substring(Math.Max(0, vm.AccountNumber.Length - 4));
                    string subject = $"Depósito realizado a su cuenta {last4Digits}";
                    string body = $@"<h3>Depósito realizado a su cuenta {last4Digits}</h3><p>Hola <strong>{vm.OwnerName}</strong>,</p><p>Se ha realizado un depósito a su cuenta terminada en <strong>{last4Digits}</strong>.</p><p><strong>Monto depositado:</strong> RD${vm.Amount:N2}</p><p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>";

                    await _emailService.SendAsync(new EmailRequestDto { To = vm.ClientEmail, Subject = subject, HtmlBody = body });
                    response.Error = "Depósito realizado exitosamente.";
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Depósito realizado, pero falló el envío de correo a la cuenta {AccountNumber}.", vm.AccountNumber);
                    response.Error = "El depósito fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico al procesar el depósito en la cuenta {AccountNumber} por el cajero {CashierId}.", vm.AccountNumber, cashierId);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error inesperado al procesar el depósito." };
            }
        }
    }
}