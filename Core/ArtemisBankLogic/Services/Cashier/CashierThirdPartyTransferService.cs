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
    public class CashierThirdPartyTransferService : ICashierThirdPartyTransferService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly ILogger<CashierThirdPartyTransferService> _logger;

        public CashierThirdPartyTransferService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor,
            ILogger<CashierThirdPartyTransferService> logger)
        {
            _savingsReadRepo = savingsReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
            _logger = logger;
        }

        public async Task<(bool HasError, string ErrorMessage, CashierThirdPartyTransferConfirmViewModel? Data)> ValidateThirdPartyTransferAsync(CashierThirdPartyTransferViewModel vm)
        {
            if (vm.Amount <= 0) return (true, "El monto de la transacción debe ser mayor que cero.", null);
            if (vm.SourceAccountNumber == vm.DestinationAccountNumber) return (true, "La cuenta origen y la cuenta destino no pueden ser la misma.", null);

            var allAccounts = await _savingsReadRepo.GetAllAsync();

            var sourceAccount = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");
            if (sourceAccount == null) return (true, "El número de cuenta origen ingresado no corresponde a una cuenta válida.", null);

            var destinationAccount = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.DestinationAccountNumber && a.Status == "Activa");
            if (destinationAccount == null) return (true, "El número de cuenta destino ingresado no corresponde a una cuenta válida.", null);

            if (sourceAccount.Balance < vm.Amount) return (true, "El monto ingresado excede el saldo disponible de la cuenta.", null);

            var sourceClientResponse = await _userQueriesService.GetByIdAsync(sourceAccount.ClientId);
            var destClientResponse = await _userQueriesService.GetByIdAsync(destinationAccount.ClientId);

            var data = new CashierThirdPartyTransferConfirmViewModel
            {
                SourceAccountId = sourceAccount.Id,
                DestinationAccountId = destinationAccount.Id,
                SourceOwnerName = $"{sourceClientResponse.Data.FirstName} {sourceClientResponse.Data.LastName}",
                SourceAccountNumber = sourceAccount.AccountNumber,
                DestinationOwnerName = $"{destClientResponse.Data.FirstName} {destClientResponse.Data.LastName}",
                DestinationAccountNumber = destinationAccount.AccountNumber,
                Amount = vm.Amount,
                SourceOwnerEmail = sourceClientResponse.Data.Email,
                DestinationOwnerEmail = destClientResponse.Data.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessThirdPartyTransferAsync(CashierThirdPartyTransferConfirmViewModel vm, string cashierId)
        {
            try
            {
                var response = new ResponseDto { HasError = false };
                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var sourceAccount = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);
                var destAccount = allAccounts.FirstOrDefault(a => a.Id == vm.DestinationAccountId);

                if (sourceAccount != null && destAccount != null)
                {
                    await _transactionProcessor.UpdateSavingsAccountBalanceAsync(sourceAccount.Id, vm.Amount, isCredit: false);
                    await _transactionProcessor.UpdateSavingsAccountBalanceAsync(destAccount.Id, vm.Amount, isCredit: true);

                    Guid.TryParse(cashierId, out Guid cashierGuid);

                    var debitTransaction = new Transaction
                    {
                        Id = Guid.NewGuid(),
                        TransactionDate = DateTime.UtcNow,
                        Amount = vm.Amount,
                        TransactionType = "DÉBITO",
                        Origin = vm.SourceAccountNumber,
                        Beneficiary = vm.DestinationAccountNumber,
                        Status = "APROBADA",
                        CashierId = cashierGuid,
                        SavingsAccountId = sourceAccount.Id,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };
                    await _transactionProcessor.CreateTransactionAsync(debitTransaction);

                    var creditTransaction = new Transaction
                    {
                        Id = Guid.NewGuid(),
                        TransactionDate = DateTime.UtcNow,
                        Amount = vm.Amount,
                        TransactionType = "CRÉDITO",
                        Origin = vm.SourceAccountNumber,
                        Beneficiary = vm.DestinationAccountNumber,
                        Status = "APROBADA",
                        CashierId = cashierGuid,
                        SavingsAccountId = destAccount.Id,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };
                    await _transactionProcessor.CreateTransactionAsync(creditTransaction);

                    _logger.LogInformation("Transferencia a terceros procesada. Origen: {SourceAccount}. Destino: {DestAccount}. Monto: {Amount}. Cajero: {CashierId}",
                        vm.SourceAccountNumber, vm.DestinationAccountNumber, vm.Amount, cashierId);
                }

                try
                {
                    string last4Source = vm.SourceAccountNumber.Substring(Math.Max(0, vm.SourceAccountNumber.Length - 4));
                    string last4Dest = vm.DestinationAccountNumber.Substring(Math.Max(0, vm.DestinationAccountNumber.Length - 4));

                    string subjectOrigin = $"Transacción realizada a la cuenta {last4Dest}";
                    string bodyOrigin = $@"<h3>Transacción realizada a la cuenta {last4Dest}</h3><p>Hola <strong>{vm.SourceOwnerName}</strong>,</p><p>Se ha realizado un envío de dinero hacia otra cuenta.</p><p><strong>Monto transferido:</strong> RD${vm.Amount:N2}</p><p><strong>Cuenta origen terminada en:</strong> {last4Source}</p><p><strong>Cuenta destino terminada en:</strong> {last4Dest}</p>";
                    await _emailService.SendAsync(new EmailRequestDto { To = vm.SourceOwnerEmail, Subject = subjectOrigin, HtmlBody = bodyOrigin });

                    string subjectDest = $"Transacción enviada desde la cuenta {last4Source}";
                    string bodyDest = $@"<h3>Transacción enviada desde la cuenta {last4Source}</h3><p>Hola <strong>{vm.DestinationOwnerName}</strong>,</p><p>Ha recibido una transacción desde otra cuenta.</p><p><strong>Monto recibido:</strong> RD${vm.Amount:N2}</p><p><strong>Cuenta origen terminada en:</strong> {last4Source}</p><p><strong>Cuenta destino terminada en:</strong> {last4Dest}</p>";
                    await _emailService.SendAsync(new EmailRequestDto { To = vm.DestinationOwnerEmail, Subject = subjectDest, HtmlBody = bodyDest });

                    response.Error = "Transacción realizada exitosamente.";
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "La transferencia se realizó, pero fallaron las notificaciones por correo.");
                    response.Error = "La transacción fue realizada correctamente, pero no fue posible enviar una o más notificaciones por correo.";
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico al procesar transferencia a terceros desde la cuenta {SourceAccount} hacia {DestAccount} por el cajero {CashierId}.",
                    vm.SourceAccountNumber, vm.DestinationAccountNumber, cashierId);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error inesperado al procesar la transferencia." };
            }
        }
    }
}