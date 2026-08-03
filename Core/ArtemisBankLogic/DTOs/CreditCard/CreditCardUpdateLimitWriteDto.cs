using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.CreditCard
{
    public class CreditCardUpdateLimitWriteDto : WriteDto
    {
        public required decimal CreditLimit { get; set; }
    }
}
