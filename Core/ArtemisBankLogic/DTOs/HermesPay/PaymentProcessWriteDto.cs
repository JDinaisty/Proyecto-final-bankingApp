using ArtemisBankLogic.DTOs.General;

namespace Core.Application.DTOs.HermesPay
{

    public class PaymentProcessWriteDto : WriteDto
    {
        public required string CardNumber { get; set; }
        public required string MonthExpirationCard { get; set; }
        public required string YearExpirationCard { get; set; }
        public required string Cvc { get; set; }
        public required decimal TransactionAmount { get; set; }
    }
}