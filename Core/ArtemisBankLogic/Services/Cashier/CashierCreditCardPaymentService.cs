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
    public class CashierCreditCardPaymentService : ICashierCreditCardPaymentService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly ILogger<CashierCreditCardPaymentService> _logger;

        public CashierCreditCardPaymentService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService,
            ITransactionProcessingService transactionProcessor,
            ILogger<CashierCreditCardPaymentService> logger)
        {
            _savingsReadRepo = savingsReadRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
            _transactionProcessor = transactionProcessor;
            _logger = logger;
        }

        public async Task<(bool HasError, string ErrorMessage, CashierCreditCardPaymentConfirmViewModel? Data)> ValidateCreditCardPaymentAsync(CashierCreditCardPaymentViewModel vm)
        {
            if (vm.Amount <= 0) return (true, "El monto a pagar debe ser mayor que cero.", null);

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");
            if (account == null) return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            var allCards = await _creditCardReadRepo.GetAllAsync();
            var card = allCards.FirstOrDefault(c => c.CardNumber == vm.CreditCardNumber && c.Status == "Activa");
            if (card == null) return (true, "El número de tarjeta ingresado no corresponde a una tarjeta válida.", null);

            if (card.CurrentDebt <= 0) return (true, "La tarjeta seleccionada no tiene deuda pendiente.", null);

            decimal effectiveAmount = Math.Min(vm.Amount, card.CurrentDebt);

            if (account.Balance < effectiveAmount) return (true, "El monto ingresado excede el saldo disponible de la cuenta.", null);

            var sourceClientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var cardClientResponse = await _userQueriesService.GetByIdAsync(card.ClientId);

            var data = new CashierCreditCardPaymentConfirmViewModel
            {
                SourceAccountId = account.Id,
                CreditCardId = card.Id,
                SourceOwnerName = $"{sourceClientResponse.Data.FirstName} {sourceClientResponse.Data.LastName}",
                SourceAccountNumber = account.AccountNumber,
                CardOwnerName = $"{cardClientResponse.Data.FirstName} {cardClientResponse.Data.LastName}",
                CardLastFourDigits = card.CardNumber.Substring(Math.Max(0, card.CardNumber.Length - 4)),
                EnteredAmount = vm.Amount,
                EffectiveAmount = effectiveAmount,
                SourceOwnerEmail = sourceClientResponse.Data.Email,
                CardOwnerEmail = cardClientResponse.Data.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessCreditCardPaymentAsync(CashierCreditCardPaymentConfirmViewModel vm, string cashierId)
        {
            try
            {
                var response = new ResponseDto { HasError = false };
                var allAccounts = await _savingsReadRepo.GetAllAsync();
                var account = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);

                var allCards = await _creditCardReadRepo.GetAllAsync();
                var card = allCards.FirstOrDefault(c => c.Id == vm.CreditCardId);

                if (account != null && card != null)
                {
                    await _transactionProcessor.UpdateSavingsAccountBalanceAsync(account.Id, vm.EffectiveAmount, isCredit: false);
                    await _transactionProcessor.UpdateCreditCardDebtAsync(card.Id, vm.EffectiveAmount, isPayment: true);

                    Guid.TryParse(cashierId, out Guid cashierGuid);
                    var transaction = new Transaction
                    {
                        Id = Guid.NewGuid(),
                        TransactionDate = DateTime.UtcNow,
                        Amount = vm.EffectiveAmount,
                        TransactionType = "DÉBITO",
                        Origin = vm.SourceAccountNumber,
                        Beneficiary = vm.CardLastFourDigits,
                        Status = "APROBADA",
                        CashierId = cashierGuid,
                        SavingsAccountId = account.Id,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };

                    await _transactionProcessor.CreateTransactionAsync(transaction);

                    _logger.LogInformation("Pago a tarjeta de crédito procesado exitosamente. Tarjeta: {CardEnd}. Monto: {Amount}. Cajero: {CashierId}",
                        vm.CardLastFourDigits, vm.EffectiveAmount, cashierId);
                }

                try
                {
                    string last4Account = vm.SourceAccountNumber.Substring(Math.Max(0, vm.SourceAccountNumber.Length - 4));
                    string subject = $"Pago realizado a la tarjeta {vm.CardLastFourDigits}";
                    string bodyTemplate = $@"<h3>Pago realizado a la tarjeta {vm.CardLastFourDigits}</h3><p>Hola <strong>{{0}}</strong>,</p><p>Se ha realizado un pago a la tarjeta de crédito terminada en <strong>{vm.CardLastFourDigits}</strong>.</p><p><strong>Monto pagado:</strong> RD${vm.EffectiveAmount:N2}</p><p><strong>Cuenta origen terminada en:</strong> {last4Account}</p><p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>";

                    await _emailService.SendAsync(new EmailRequestDto { To = vm.CardOwnerEmail, Subject = subject, HtmlBody = string.Format(bodyTemplate, vm.CardOwnerName) });

                    if (vm.CardOwnerEmail != vm.SourceOwnerEmail)
                    {
                        await _emailService.SendAsync(new EmailRequestDto { To = vm.SourceOwnerEmail, Subject = subject, HtmlBody = string.Format(bodyTemplate, vm.SourceOwnerName) });
                    }

                    response.Error = "Pago procesado exitosamente.";
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "El pago a la tarjeta {CardEnd} fue realizado, pero falló el envío de correos.", vm.CardLastFourDigits);
                    response.Error = "El pago fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico al procesar el pago a la tarjeta terminada en {CardEnd} por el cajero {CashierId}.", vm.CardLastFourDigits, cashierId);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error inesperado al procesar el pago." };
            }
        }
    }
}