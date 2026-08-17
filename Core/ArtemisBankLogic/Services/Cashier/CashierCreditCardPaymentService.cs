using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using Core.Application.Interfaces.Identity;
using Core.Domain.Entities;

namespace ArtemisBankLogic.Services
{
    public class CashierCreditCardPaymentService : ICashierCreditCardPaymentService
    {
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericReadRepository<CreditCard> _creditCardReadRepo;
        private readonly IGenericWriteRepository<CreditCard> _creditCardWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IUserQueriesService _userQueriesService;
        private readonly IEmailService _emailService;

        public CashierCreditCardPaymentService(
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericReadRepository<CreditCard> creditCardReadRepo,
            IGenericWriteRepository<CreditCard> creditCardWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            IUserQueriesService userQueriesService,
            IEmailService emailService)
        {
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _creditCardReadRepo = creditCardReadRepo;
            _creditCardWriteRepo = creditCardWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _userQueriesService = userQueriesService;
            _emailService = emailService;
        }

        public async Task<(bool HasError, string ErrorMessage, CashierCreditCardPaymentConfirmViewModel? Data)> ValidateCreditCardPaymentAsync(CashierCreditCardPaymentViewModel vm)
        {
            if (vm.Amount <= 0)
                return (true, "El monto a pagar debe ser mayor que cero.", null);

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.AccountNumber == vm.SourceAccountNumber && a.Status == "Activa");

            if (account == null)
                return (true, "El número de cuenta ingresado no corresponde a una cuenta válida.", null);

            var allCards = await _creditCardReadRepo.GetAllAsync();
            var card = allCards.FirstOrDefault(c => c.CardNumber == vm.CreditCardNumber && c.Status == "Activa");

            if (card == null)
                return (true, "El número de tarjeta ingresado no corresponde a una tarjeta válida.", null);

            if (card.CurrentDebt <= 0)
                return (true, "La tarjeta seleccionada no tiene deuda pendiente.", null);

            decimal effectiveAmount = Math.Min(vm.Amount, card.CurrentDebt);

            if (account.Balance < effectiveAmount)
                return (true, "El monto ingresado excede el saldo disponible de la cuenta.", null);

            var sourceClientResponse = await _userQueriesService.GetByIdAsync(account.ClientId);
            var cardClientResponse = await _userQueriesService.GetByIdAsync(card.ClientId);

            var sourceClient = sourceClientResponse.Data;
            var cardClient = cardClientResponse.Data;

            var data = new CashierCreditCardPaymentConfirmViewModel
            {
                SourceAccountId = account.Id,
                CreditCardId = card.Id,
                SourceOwnerName = $"{sourceClient.FirstName} {sourceClient.LastName}",
                SourceAccountNumber = account.AccountNumber,
                CardOwnerName = $"{cardClient.FirstName} {cardClient.LastName}",
                CardLastFourDigits = card.CardNumber.Substring(Math.Max(0, card.CardNumber.Length - 4)),
                EnteredAmount = vm.Amount,
                EffectiveAmount = effectiveAmount,
                SourceOwnerEmail = sourceClient.Email,
                CardOwnerEmail = cardClient.Email
            };

            return (false, string.Empty, data);
        }

        public async Task<ResponseDto> ProcessCreditCardPaymentAsync(CashierCreditCardPaymentConfirmViewModel vm, string cashierId)
        {
            var response = new ResponseDto { HasError = false };

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var account = allAccounts.FirstOrDefault(a => a.Id == vm.SourceAccountId);

            var allCards = await _creditCardReadRepo.GetAllAsync();
            var card = allCards.FirstOrDefault(c => c.Id == vm.CreditCardId);

            if (account != null && card != null)
            {
                await _savingsWriteRepo.UpdateAsync(account.Id, a => { a.Balance -= vm.EffectiveAmount; });
                await _creditCardWriteRepo.UpdateAsync(card.Id, c => { c.CurrentDebt -= vm.EffectiveAmount; });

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
                await _transactionWriteRepo.CreateAsync(transaction);
            }

            try
            {
                string last4Account = vm.SourceAccountNumber.Substring(Math.Max(0, vm.SourceAccountNumber.Length - 4));
                string subject = $"Pago realizado a la tarjeta {vm.CardLastFourDigits}";
                string bodyTemplate = $@"
                    <h3>Pago realizado a la tarjeta {vm.CardLastFourDigits}</h3>
                    <p>Hola <strong>{{0}}</strong>,</p>
                    <p>Se ha realizado un pago a la tarjeta de crédito terminada en <strong>{vm.CardLastFourDigits}</strong>.</p>
                    <p><strong>Monto pagado:</strong> RD${vm.EffectiveAmount:N2}</p>
                    <p><strong>Cuenta origen terminada en:</strong> {last4Account}</p>
                    <p><strong>Fecha y hora:</strong> {DateTime.Now:dd/MM/yyyy hh:mm:ss tt}</p>
                    <p><i>Si usted no reconoce esta operación, comuníquese con la entidad bancaria.</i></p>";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = vm.CardOwnerEmail,
                    Subject = subject,
                    HtmlBody = string.Format(bodyTemplate, vm.CardOwnerName)
                });

                if (vm.CardOwnerEmail != vm.SourceOwnerEmail)
                {
                    await _emailService.SendAsync(new EmailRequestDto
                    {
                        To = vm.SourceOwnerEmail,
                        Subject = subject,
                        HtmlBody = string.Format(bodyTemplate, vm.SourceOwnerName)
                    });
                }

                response.Error = "Pago procesado exitosamente.";
            }
            catch
            {
                response.Error = "El pago fue realizado correctamente, pero no fue posible enviar el correo de notificación.";
            }

            return response;
        }
    }
}