using Application.DTOs;
using Application.Interfaces.Generics;
using Application.Interfaces.Services;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using ArtemisBankLogic.Interfaces.Services.Client;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using Core.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ArtemisBankLogic.Services.Client
{
    public class CashAdvanceService : ICashAdvanceService
    {
        private readonly IGenericReadRepository<CreditCard> _cardReadRepo;
        private readonly IGenericReadRepository<SavingsAccount> _accountReadRepo;
        private readonly ITransactionProcessingService _transactionProcessor;
        private readonly IEmailService _emailService;
        private readonly ILogger<CashAdvanceService> _logger;

        public CashAdvanceService(
            IGenericReadRepository<CreditCard> cardReadRepo,
            IGenericReadRepository<SavingsAccount> accountReadRepo,
            ITransactionProcessingService transactionProcessor,
            IEmailService emailService,
            ILogger<CashAdvanceService> logger)
        {
            _cardReadRepo = cardReadRepo;
            _accountReadRepo = accountReadRepo;
            _transactionProcessor = transactionProcessor;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<ResponseDto> ProcessCashAdvanceAsync(CashAdvanceViewModel vm, string clientId)
        {
            try
            {
                if (vm.Amount <= 0)
                    return new ResponseDto { HasError = true, Error = "El monto del avance debe ser mayor que cero." };

                var card = await _cardReadRepo.GetFirstOrDefaultAsync(c => c.Id == vm.SourceCreditCardId && c.ClientId.ToString() == clientId);
                if (card == null)
                    return new ResponseDto { HasError = true, Error = "La tarjeta seleccionada no existe o no le pertenece." };

                if (card.Status != "Activa")
                    return new ResponseDto { HasError = true, Error = "La tarjeta seleccionada no se encuentra activa." };

                if (IsCardExpired(card.ExpirationDate))
                    return new ResponseDto { HasError = true, Error = "La tarjeta seleccionada se encuentra vencida." };

                var account = await _accountReadRepo.GetFirstOrDefaultAsync(a => a.Id == vm.DestinationAccountId && a.ClientId.ToString() == clientId);
                if (account == null)
                    return new ResponseDto { HasError = true, Error = "La cuenta de ahorro seleccionada no existe o no le pertenece." };

                if (account.Status != "Activa")
                    return new ResponseDto { HasError = true, Error = "La cuenta de ahorro seleccionada no se encuentra activa." };

                decimal availableCredit = card.CreditLimit - card.CurrentDebt;
                decimal interest = vm.Amount * 0.0625m;
                decimal totalToCharge = vm.Amount + interest;

                if (totalToCharge > availableCredit)
                {
                    // Consumo fallido usando TransactionProcessor
                    var failedConsumption = new Consumption
                    {
                        Id = Guid.NewGuid(),
                        CreditCardId = card.Id,
                        Date = DateTime.UtcNow,
                        Amount = totalToCharge,
                        CommerceName = "AVANCE",
                        Status = "RECHAZADO",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _transactionProcessor.CreateConsumptionAsync(failedConsumption);

                    _logger.LogWarning("Avance de efectivo rechazado. Tarjeta: {CardEnd}. Monto solicitado: {Amount}. Total a cargar: {Total}. Crédito disponible: {Available}.",
                        card.CardNumber.Substring(12), vm.Amount, totalToCharge, availableCredit);

                    return new ResponseDto { HasError = true, Error = "El avance solicitado excede el crédito disponible de la tarjeta seleccionada." };
                }

                // Uso de TransactionProcessor
                await _transactionProcessor.UpdateSavingsAccountBalanceAsync(account.Id, vm.Amount, isCredit: true);
                await _transactionProcessor.UpdateCreditCardDebtAsync(card.Id, totalToCharge, isPayment: false);

                var transaction = new Transaction
                {
                    Id = Guid.NewGuid(),
                    SavingsAccountId = account.Id,
                    TransactionDate = DateTime.UtcNow,
                    Amount = vm.Amount,
                    TransactionType = "CRÉDITO",
                    Origin = card.CardNumber.Substring(12),
                    Beneficiary = account.AccountNumber,
                    Status = "APROBADA",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _transactionProcessor.CreateTransactionAsync(transaction);

                var consumption = new Consumption
                {
                    Id = Guid.NewGuid(),
                    CreditCardId = card.Id,
                    Date = DateTime.UtcNow,
                    Amount = totalToCharge,
                    CommerceName = "AVANCE",
                    Status = "APROBADO",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _transactionProcessor.CreateConsumptionAsync(consumption);

                _logger.LogInformation("Avance de efectivo exitoso. Tarjeta: {CardEnd}. Cuenta: {AccountEnd}. Monto: {Amount}. Total Cargado (con 6.25%): {Total}.",
                    card.CardNumber.Substring(12), account.AccountNumber.Substring(5), vm.Amount, totalToCharge);

                try
                {
                    string clientEmail = "cliente@artemis.com"; // En un caso real usarías IUserQueriesService

                    string emailBody = $@"
                        Hola,
                        <br/><br/>
                        Se ha realizado un avance de efectivo desde su tarjeta terminada en {card.CardNumber.Substring(12)}.
                        <br/><br/>
                        Monto depositado: RD${vm.Amount:N2}<br/>
                        Interés aplicado: RD${interest:N2}<br/>
                        Total cargado a la tarjeta: RD${totalToCharge:N2}<br/>
                        Cuenta destino terminada en: {account.AccountNumber.Substring(5)}<br/>
                        Fecha y hora: {DateTime.UtcNow:dd/MM/yyyy HH:mm:ss} UTC
                        <br/><br/>
                        Si usted no reconoce esta operación, comuníquese con la entidad bancaria.";

                    await _emailService.SendAsync(new EmailRequestDto
                    {
                        To = clientEmail,
                        Subject = $"Avance de efectivo desde la tarjeta {card.CardNumber.Substring(12)}",
                        HtmlBody = emailBody
                    });
                }
                catch (Exception emailEx)
                {
                    _logger.LogError(emailEx, "El avance fue realizado correctamente, pero no fue posible enviar el correo de notificación al cliente {ClientId}.", clientId);
                }

                return new ResponseDto { HasError = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno al procesar el avance de efectivo para el cliente {ClientId}.", clientId);
                return new ResponseDto { HasError = true, Error = "Ocurrió un error inesperado al procesar la solicitud." };
            }
        }

        private bool IsCardExpired(string expirationDate)
        {
            if (string.IsNullOrWhiteSpace(expirationDate) || expirationDate.Length != 5) return true;

            if (int.TryParse(expirationDate.Substring(0, 2), out int month) &&
                int.TryParse(expirationDate.Substring(3, 2), out int year))
            {
                int currentYear = DateTime.UtcNow.Year % 100;
                int currentMonth = DateTime.UtcNow.Month;

                if (year < currentYear) return true;
                if (year == currentYear && month < currentMonth) return true;

                return false;
            }
            return true;
        }
    }
}