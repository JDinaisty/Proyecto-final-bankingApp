using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.DTOs.Loan
{
    public class LoanUpdateRateWriteDto : WriteDto
    {
        public required decimal AnnualInterestRate { get; set; }
    }
}
