using MediatR;
using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.Features.HermesPay.Commands
{
    public class ProcessPaymentCommand : IRequest<ResponseDto>
    {
        // Datos de la URL
        public Guid UrlCommerceId { get; set; }

        // Datos del Token JWT
        public string UserRole { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public Guid? TokenCommerceId { get; set; } // El ID del comercio si el rol es "Comercio"

        // Datos del Body
        public string CardNumber { get; set; } = string.Empty;
        public string MonthExpirationCard { get; set; } = string.Empty;
        public string YearExpirationCard { get; set; } = string.Empty;
        public string Cvc { get; set; } = string.Empty;
        public decimal TransactionAmount { get; set; }
    }
}