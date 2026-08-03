using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Transaction
{
    public class TransferWriteDto : WriteDto
    {
        public required string SourceAccountNumber { get; set; }
        public required string DestinationAccountNumber { get; set; }
        public required decimal Amount { get; set; }
    }
}
