using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Services
{
    public class CashierWithdrawalService : ICashierWithdrawalService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly ILogger<CashierWithdrawalService> _logger;

        public CashierWithdrawalService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor,
            ILogger<CashierWithdrawalService> logger)
        {
            _savingsReadRepo = savingsReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
            _logger = logger;
        }

        public async Task<(bool HasError, string ErrorMessage, WithdrawalConfirmViewModel? Data)> ValidateWithdrawalAsync(WithdrawalViewModel vm)
        {
            if (vm.Amount <= 0) return (true, "El monto a retirar debe ser mayor que cero.", null);

            var accounts = await _savingsReadRepo.GetAllAsync();
            var account = accounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");

            if (account == null) return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            if (account.Balance < vm.Amount) return (true, "El monto ingresado excede el saldo disponible de la cuenta.", null);

            var clientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);

            if (clientResponse.HasError || clientResponse.Data == null)
                return (true, "No se pudo recuperar la información del propietario de la cuenta.", null);

            var data = new WithdrawalConfirmViewModel
            {
                AccountId = account.Id,
                AccountNumber = account.AccountNumber,
                OwnerName = $"{clientResponse.Data.FirstName} {clientResponse.Data.LastName}",
                Amount = vm.Amount,
                ClientEmail = clientResponse.Data.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessWithdrawalAsync(WithdrawalConfirmViewModel vm, string cashierId)
        {
            try
            {
                var response = new ResponseDto { HasError = false };

                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var account = allAccounts.FirstOrDefault(a => a.Id == vm.AccountId);

                if (account != null)
                {
                    if (account.Balance < vm.Amount)
                    {
                        _logger.LogWarning("Intento de retiro rechazado por fondos insuficientes. Cuenta: {AccountNumber}. Monto solicitado: {Amount}. Cajero: {CashierId}",
                            vm.AccountNumber, vm.Amount, cashierId);
                        return new ResponseDto { HasError = true, Error = "Fondos insuficientes para procesar la transacción." };
                    }

                    await _transactionProcessor.UpdateSavingsAccountBalanceAsync(account.Id, vm.Amount, isCredit: false);

                    Guid.TryParse(cashierId, out Guid cashierGuid);
                    var transaction = new Transaction
                    {
                        Id = Guid.NewGuid(),
                        TransactionDate = DateTime.UtcNow,
                        Amount = vm.Amount,
                        TransactionType = "DÉBITO",
                        Origin = account.AccountNumber,
                        Beneficiary = "RETIRO",
                        Status = "APROBADA",
                        CashierId = cashierGuid,
                        SavingsAccountId = account.Id,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };

                    await _transactionProcessor.CreateTransactionAsync(transaction);

                    _logger.LogInformation("Retiro procesado exitosamente. Cuenta: {AccountNumber}. Monto: {Amount}. Cajero: {CashierId}",
                        vm.AccountNumber, vm.Amount, cashierId);
                }

                try
                {
                    string last4Digits = vm.AccountNumber.Substring(Math.Max(0, vm.AccountNumber.Length - 4));
                    string subject = $"Retiro realizado desde su cuenta {last4Digits}";
                    string body = $@"<h3>Retiro realizado desde su cuenta {last4Digits}</h3><p>Hola <strong>{vm.OwnerName}</strong>,</p><p>Se ha realizado un retiro desde su cuenta terminada en <strong>{last4Digits}</strong>.</p><p><strong>Monto retirado:</strong> RD${vm.Amount:N2}</p><p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>";

                    await _emailService.SendAsync(new EmailRequestDto { To = vm.ClientEmail, Subject = subject, HtmlBody = body });
                    response.Error = "Retiro procesado exitosamente.";
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Retiro completado en la cuenta {AccountNumber}, pero falló el envío de correo de notificación.", vm.AccountNumber);
                    response.Error = "El retiro fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico al procesar retiro en la cuenta {AccountNumber} por el cajero {CashierId}.", vm.AccountNumber, cashierId);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error inesperado al procesar el retiro." };
            }
        }
    }
}