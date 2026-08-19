using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Application.Interfaces.Services;
using Application.DTOs; // Tu DTO de correos real
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ArtemisBankLogic.Features.HermesPay.Commands
{
    public class ProcessPaymentCommandHandler : IRequestHandler<ProcessPaymentCommand, ResponseDto>
    {
        private readonly IGenericReadRepository<Commerce> _commerceReadRepo;
        private readonly IGenericReadRepository<CreditCard> _cardReadRepo;
        private readonly IGenericWriteRepository<CreditCard> _cardWriteRepo;
        private readonly IGenericReadRepository<SavingsAccount> _savingsReadRepo;
        private readonly IGenericWriteRepository<SavingsAccount> _savingsWriteRepo;
        private readonly IGenericWriteRepository<Transaction> _transactionWriteRepo;
        private readonly IGenericWriteRepository<Consumption> _consumptionWriteRepo;
        private readonly IEmailService _emailService;
        private readonly ILogger<ProcessPaymentCommandHandler> _logger;

        public ProcessPaymentCommandHandler(
            IGenericReadRepository<Commerce> commerceReadRepo,
            IGenericReadRepository<CreditCard> cardReadRepo,
            IGenericWriteRepository<CreditCard> cardWriteRepo,
            IGenericReadRepository<SavingsAccount> savingsReadRepo,
            IGenericWriteRepository<SavingsAccount> savingsWriteRepo,
            IGenericWriteRepository<Transaction> transactionWriteRepo,
            ILogger<ProcessPaymentCommandHandler> logger,
            IGenericWriteRepository<Consumption> consumptionWriteRepo,
            IEmailService emailService)
        {
            _commerceReadRepo = commerceReadRepo;
            _cardReadRepo = cardReadRepo;
            _cardWriteRepo = cardWriteRepo;
            _savingsReadRepo = savingsReadRepo;
            _savingsWriteRepo = savingsWriteRepo;
            _transactionWriteRepo = transactionWriteRepo;
            _consumptionWriteRepo = consumptionWriteRepo;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<ResponseDto> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
        {
            var response = new ResponseDto { HasError = false };

            // Usamos Guid como dicta tu clase
            Guid targetCommerceId = request.UrlCommerceId;
            if (request.UserRole == "Comercio")
            {
                if (!request.TokenCommerceId.HasValue)
                {
                    response.HasError = true;
                    response.Error = "FORBIDDEN";
                    return response;
                }
                targetCommerceId = request.TokenCommerceId.Value;
            }

            var allCommerces = await _commerceReadRepo.GetAllAsync();
            var commerce = allCommerces.FirstOrDefault(c => c.Id == targetCommerceId);

            if (commerce == null)
            {
                response.HasError = true;
                response.Error = "NOT_FOUND";
                return response;
            }
            if (!commerce.IsActive)
            {
                response.HasError = true;
                response.Error = "El comercio asociado se encuentra inactivo.";
                return response;
            }

            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var commerceMainAccount = allAccounts.FirstOrDefault(a => a.Type == "Principal" && a.Status == "Activa");

            if (commerceMainAccount == null)
            {
                response.HasError = true;
                response.Error = "El usuario de comercio no tiene una cuenta de ahorro principal activa.";
                return response;
            }

            var allCards = await _cardReadRepo.GetAllAsync();
            var card = allCards.FirstOrDefault(c => c.CardNumber == request.CardNumber);

            if (card == null || card.Status != "Activa")
            {
                response.HasError = true;
                response.Error = "La tarjeta no existe o está inactiva.";
                return response;
            }

            // Usamos CVCHash como dicta tu entidad
            string hashedCvcInput = HashCvcSha256(request.Cvc);
            if (card.CVCHash != hashedCvcInput)
            {
                response.HasError = true;
                response.Error = "Los datos de la tarjeta no coinciden (CVC).";
                return response;
            }

            string expDateStr = $"01/{request.MonthExpirationCard}/{request.YearExpirationCard}";
            if (DateTime.TryParse(expDateStr, out DateTime expirationDate))
            {
                var lastDayOfExpMonth = expirationDate.AddMonths(1).AddDays(-1);
                if (DateTime.UtcNow > lastDayOfExpMonth)
                {
                    response.HasError = true;
                    response.Error = "La tarjeta se encuentra vencida.";
                    return response;
                }
            }

            decimal availableCredit = card.CreditLimit - card.CurrentDebt;

            if (request.TransactionAmount > availableCredit)
            {
                // Usamos CommerceName y Date como dicta tu entidad Consumption
                var rejectedConsumption = new Consumption
                {
                    CreditCardId = card.Id,
                    CommerceName = commerce.Name,
                    Amount = request.TransactionAmount,
                    Date = DateTime.UtcNow,
                    Status = "RECHAZADO"
                };
                await _consumptionWriteRepo.CreateAsync(rejectedConsumption);

                response.HasError = true;
                response.Error = "El monto de la transacción excede el crédito disponible de la tarjeta.";
                return response;
            }

            await _cardWriteRepo.UpdateAsync(card.Id, c => c.CurrentDebt += request.TransactionAmount);
            await _savingsWriteRepo.UpdateAsync(commerceMainAccount.Id, a => a.Balance += request.TransactionAmount);

            string lastFourDigits = request.CardNumber.Substring(request.CardNumber.Length - 4);
            var currentDate = DateTime.UtcNow;

            var trans = new Transaction
            {
                TransactionDate = currentDate,
                Amount = request.TransactionAmount,
                TransactionType = "CRÉDITO",
                Origin = lastFourDigits,
                Beneficiary = commerceMainAccount.AccountNumber,
                Status = "APROBADA",
                SavingsAccountId = commerceMainAccount.Id
            };
            await _transactionWriteRepo.CreateAsync(trans);

            var approvedConsumption = new Consumption
            {
                CreditCardId = card.Id,
                CommerceName = commerce.Name,
                Amount = request.TransactionAmount,
                Date = currentDate,
                Status = "APROBADO"
            };
            await _consumptionWriteRepo.CreateAsync(approvedConsumption);

            try
            {
                string dateStr = currentDate.ToString("dd/MM/yyyy");
                string timeStr = currentDate.ToString("HH:mm:ss");

                string clientEmailBody = $@"
                    Hola,<br><br>
                    Se ha realizado un consumo con su tarjeta terminada en <b>{lastFourDigits}</b>.<br><br>
                    <b>Comercio:</b> {commerce.Name}<br>
                    <b>Monto:</b> RD${request.TransactionAmount}<br>
                    <b>Fecha y hora:</b> {dateStr} a las {timeStr}<br><br>
                    Si usted no reconoce esta operación, comuníquese con la entidad bancaria.
                ";

                // Usamos EmailRequestDto con To, Subject y HtmlBody
                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = "correo_del_cliente@ejemplo.com",
                    Subject = $"Consumo realizado con la tarjeta {lastFourDigits}",
                    HtmlBody = clientEmailBody
                });

                string commerceEmailBody = $@"
                    Hola {commerce.Name},<br><br>
                    Ha recibido un nuevo pago mediante Hermes Pay.<br><br>
                    <b>Tarjeta terminada en:</b> {lastFourDigits}<br>
                    <b>Monto recibido:</b> RD${request.TransactionAmount}<br>
                    <b>Fecha y hora:</b> {dateStr} a las {timeStr}<br><br>
                    Este mensaje sirve como constancia del pago recibido.
                ";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = "correo_del_comercio@ejemplo.com",
                    Subject = $"Pago recibido a través de tarjeta {lastFourDigits}",
                    HtmlBody = commerceEmailBody
                });
            }
            catch (Exception)
            {
                // Manejo de error silencioso
            }
            _logger.LogInformation(
                "Pago procesado exitosamente vía Hermes Pay. Comercio: {CommerceName} (ID: {CommerceId}), Monto: RD${Amount}, Tarjeta terminada en: {Last4Digits}, Usuario: {UserId}",
                commerce.Name,
                commerce.Id,
                request.TransactionAmount,
                lastFourDigits,
                request.UserId);

            return response;
        }

        private string HashCvcSha256(string cvc)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(cvc));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}