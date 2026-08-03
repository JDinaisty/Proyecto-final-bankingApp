using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Transaction
{
    public class LoanPaymentWriteDto : WriteDto
    {
        public required string SourceAccountNumber { get; set; }
        public required string LoanNumber { get; set; }
        public required decimal Amount { get; set; }
    }

}
