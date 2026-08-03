using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public class CreditCardWriteDto : WriteDto
    {
        public required Guid ClientId { get; set; }
        public required decimal CreditLimit { get; set; }
    }
}
