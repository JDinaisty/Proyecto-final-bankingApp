using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Transaction
{
    public class WithdrawalWriteDto : WriteDto
    {
        public required string SourceAccountNumber { get; set; }
        public required decimal Amount { get; set; }
    }
}
