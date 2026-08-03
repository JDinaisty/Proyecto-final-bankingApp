using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Transaction
{
    public class DepositWriteDto : WriteDto
    {
        public required string DestinationAccountNumber { get; set; }
        public required decimal Amount { get; set; }
    }
}
