using MediatR;
using Application.Interfaces.Generics;
using Core.Domain.Entities;
using ArtemisBankLogic.DTOs.General;
using Application.Interfaces.Services;
using Application.DTOs;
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
            var allCommerces = await _commerceReadRepo.GetAllAsync();

            Guid targetCommerceId = request.UrlCommerceId;

            // Regla de Comportamiento: Comercio usa su propio ID, ignora la URL
            if (request.UserRole == "Comercio")
            {
                var userCommerce = allCommerces.FirstOrDefault(c => c.ApplicationUserId.ToString() == request.UserId);
                if (userCommerce == null)
                {
                    response.HasError = true;
                    response.Error = "FORBIDDEN";
                    return response;
                }
                targetCommerceId = userCommerce.Id;
            }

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

            if (string.IsNullOrEmpty(commerce.ApplicationUserId.ToString()) || !Guid.TryParse(commerce.ApplicationUserId.ToString(), out Guid commerceUserId))
            {
                response.HasError = true;
                response.Error = "El comercio no tiene un usuario válido asociado.";
                return response;
            }

            // CORRECCIÓN CLAVE: Buscar la cuenta principal DEL COMERCIO, no la primera que aparezca en la BD
            var allAccounts = await _savingsReadRepo.GetAllAsync();
            var commerceMainAccount = allAccounts.FirstOrDefault(a => a.ClientId == commerceUserId && a.Type == "Principal" && a.Status == "Activa");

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

            string hashedCvcInput = HashCvcSha256(request.Cvc);
            if (card.CVCHash != hashedCvcInput)
            {
                response.HasError = true;
                response.Error = "Los datos de la tarjeta no coinciden.";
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

            if (request.TransactionAmount <= 0)
            {
                response.HasError = true;
                response.Error = "El monto de la transacción debe ser mayor que cero.";
                return response;
            }

            decimal availableCredit = card.CreditLimit - card.CurrentDebt;

            if (request.TransactionAmount > availableCredit)
            {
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

            // Procesar la transacción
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

            // Envío de Notificaciones
            try
            {
                string dateStr = currentDate.ToString("dd/MM/yyyy");
                string timeStr = currentDate.ToString("hh:mm:ss tt");

                string clientEmailBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 8px;'>
                        <h2 style='color: #0d6efd; text-align: center;'>Consumo Registrado</h2>
                        <p>Hola,</p>
                        <p>Se ha realizado un consumo con su tarjeta terminada en <b>{lastFourDigits}</b>.</p>
                        <ul>
                            <li><b>Comercio:</b> {commerce.Name}</li>
                            <li><b>Monto:</b> RD${request.TransactionAmount:N2}</li>
                            <li><b>Fecha y hora:</b> {dateStr} a las {timeStr}</li>
                        </ul>
                        <p style='color: #888; font-size: 12px; margin-top: 30px;'>Si usted no reconoce esta operación, comuníquese con Artemis Bank Pro.</p>
                    </div>
                ";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    // En un escenario real, buscaríamos el User del card.ClientId para sacar su correo real.
                    To = "correo_del_cliente_de_la_tarjeta@artemis.com",
                    Subject = $"Consumo realizado con la tarjeta {lastFourDigits}",
                    HtmlBody = clientEmailBody
                });

                string commerceEmailBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 8px;'>
                        <h2 style='color: #198754; text-align: center;'>Pago Recibido</h2>
                        <p>Hola <b>{commerce.Name}</b>,</p>
                        <p>Ha recibido un nuevo pago mediante Hermes Pay.</p>
                        <ul>
                            <li><b>Tarjeta terminada en:</b> {lastFourDigits}</li>
                            <li><b>Monto recibido:</b> RD${request.TransactionAmount:N2}</li>
                            <li><b>Fecha y hora:</b> {dateStr} a las {timeStr}</li>
                        </ul>
                        <p style='color: #888; font-size: 12px; margin-top: 30px;'>Este mensaje sirve como constancia del pago recibido.</p>
                    </div>
                ";

                await _emailService.SendAsync(new EmailRequestDto
                {
                    To = commerce.Email, // Usamos el correo real del comercio guardado en base de datos
                    Subject = $"Pago recibido a través de tarjeta {lastFourDigits}",
                    HtmlBody = commerceEmailBody
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "El pago de HermesPay fue exitoso pero falló el envío de correos.");
            }

            _logger.LogInformation(
                "Pago procesado exitosamente vía Hermes Pay. Comercio: {CommerceName}, Monto: RD${Amount}",
                commerce.Name,
                request.TransactionAmount);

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